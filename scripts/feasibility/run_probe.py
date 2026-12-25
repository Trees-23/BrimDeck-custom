"""Read-only production inspection + writes confined to disposable probe directories.

Run with Python 3.11+. Requires a built QuotaBridgeProbe.dll and Ubuntu Python.
No model requests, production switches, database mutations, or saved credentials.
"""
from __future__ import annotations

import argparse
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import sqlite3
import subprocess
import tempfile
import urllib.error
import urllib.request
import uuid


ROOT = Path(__file__).resolve().parents[2]
CHECKS: list[dict] = []


def check(name, passed, detail=""):
    CHECKS.append(dict(name=name, passed=bool(passed), detail=detail))
    print(("PASS " if passed else "FAIL ") + name, flush=True)


def stamp(paths):
    return {str(p): hashlib.sha256(p.read_bytes()).hexdigest() if p.is_file() else None for p in paths}


def wsl(script, payload=None):
    # Code is fixed probe code, not user input; data travels on stdin, never in argv.
    code = "exec(bytes.fromhex('" + script.encode().hex() + "'))"
    r = subprocess.run(["wsl.exe", "-d", "Ubuntu", "--exec", "python3", "-c", code],
                       input=json.dumps(payload), capture_output=True, text=True,
                       encoding="utf-8", errors="replace", timeout=35)
    if r.returncode:
        raise RuntimeError("WSL probe failed (output suppressed)")
    return json.loads(r.stdout)


def fixture(environment, tool, revision):
    if tool == "claude":
        return json.dumps({"env": {"ANTHROPIC_API_KEY": "fixture-" + environment + revision,
                                   "ANTHROPIC_BASE_URL": "https://fixture.invalid"},
                           "model": "fixture-model-" + revision,
                           "hooks": {"probe": "preserve"}, "permissions": {"allow": []}})
    return '# preserve-comment\nmodel = "fixture-' + revision + '"\nmodel_provider = "probe"\n' + \
        '[model_providers.probe]\nname = "probe"\nbase_url = "https://fixture.invalid"\n' + \
        'wire_api = "responses"\n[mcp_servers.keep]\ncommand = "fixture-only"\n'


def environment_probe():
    identifier = uuid.uuid4().hex
    info = wsl("import os,json; print(json.dumps({'user':os.getlogin() if False else __import__('getpass').getuser(), 'home':os.path.expanduser('~')}))")
    check("wsl_target_user_resolves", info["user"] == "kdm")
    remote = "/tmp/brimdeck-feasibility-" + identifier
    wsl("import os,json,sys; p=json.load(sys.stdin); os.mkdir(p,0o700); print(json.dumps({'created':True}))", remote)
    share = Path("\\\\wsl.localhost\\Ubuntu" + remote.replace("/", "\\"))
    try:
        with tempfile.TemporaryDirectory(prefix="brimdeck-feasibility-windows-") as local:
            roots = {"windows": Path(local), "wsl": share}
            files = {}
            for env, base in roots.items():
                for tool, rel in [("claude", ".claude/settings.json"), ("codex", ".codex/config.toml")]:
                    p = base / rel
                    p.parent.mkdir(parents=True)
                    p.write_text(fixture(env, tool, "A"), encoding="utf-8")
                    files[(env, tool)] = p
            for target, p in files.items():
                before = stamp(files.values())
                candidate = p.with_name(p.name + ".probe-new")
                candidate.write_text(fixture(*target, "B"), encoding="utf-8")
                os.replace(candidate, p)
                after = stamp(files.values())
                changed = [k for k, q in files.items() if before[str(q)] != after[str(q)]]
                check("isolated_atomic_write_" + "_".join(target), changed == [target])
            import tomllib
            for (env, tool), p in files.items():
                data = json.loads(p.read_text(encoding="utf-8")) if tool == "claude" else tomllib.loads(p.read_text(encoding="utf-8"))
                check("preserved_fixture_settings_" + env + "_" + tool,
                      data.get("hooks", {}).get("probe") == "preserve" if tool == "claude" else data["mcp_servers"]["keep"]["command"] == "fixture-only")
            linux = wsl("import json,sys,pathlib; root=pathlib.Path(json.load(sys.stdin)); print(json.dumps({'claude':json.loads((root/'.claude/settings.json').read_text())['model'],'codex':(root/'.codex/config.toml').read_text()}))", remote)
            check("windows_writes_are_visible_inside_wsl", linux["claude"] == "fixture-model-B" and 'fixture-B' in linux["codex"])
            wsl("import json,sys,pathlib,os; p=pathlib.Path(json.load(sys.stdin))/'.claude/settings.json'; d=json.loads(p.read_text()); d['model']='fixture-linux-side'; t=p.with_suffix('.probe'); t.write_text(json.dumps(d)); os.replace(t,p); print(json.dumps({'ok':True}))", remote)
            check("wsl_writes_are_visible_from_windows", json.loads(files[("wsl", "claude")].read_text())["model"] == "fixture-linux-side")
            # Filesystem primitive check only, not a multi-file transaction test.
            p = files[("wsl", "codex")]
            before = p.read_bytes()
            blocked = share / "nonempty-target"
            blocked.mkdir(); (blocked / "keep").write_text("fixture")
            candidate = share / "failure-candidate"
            candidate.write_text("fixture")
            try:
                os.replace(candidate, blocked)
                check("failed_atomic_replace_does_not_overwrite_nonempty_directory", False)
            except OSError:
                check("failed_atomic_replace_does_not_overwrite_nonempty_directory", p.read_bytes() == before and (blocked/"keep").read_text() == "fixture")
    finally:
        wsl("import json,sys,shutil; p=json.load(sys.stdin); assert p.startswith('/tmp/brimdeck-feasibility-') and len(p.rsplit('/',1)[-1])==53; shutil.rmtree(p); print(json.dumps({'removed':True}))", remote)


def source_probe(cc):
    def read(p): return (cc / "src-tauri/src" / p).read_text(encoding="utf-8")
    settings = read("settings.rs")
    provider = read("services/provider/mod.rs")
    db = read("database/dao/providers.rs")
    profile = read("services/profile.rs")
    parser = read("deeplink/parser.rs")
    conditions = {
        "single_global_settings_store": "static SETTINGS_STORE: OnceLock<RwLock<AppSettings>>" in settings,
        "one_directory_per_tool": "pub claude_config_dir: Option<String>" in settings and "pub codex_config_dir: Option<String>" in settings,
        "current_provider_has_no_environment_argument": "pub fn get_current_provider(app_type: &AppType)" in settings,
        "database_current_pointer_scoped_to_tool": "UPDATE providers SET is_current = 0 WHERE app_type = ?1" in db,
        "switch_service_has_no_environment_argument": "pub fn switch(state: &AppState, app_type: AppType, id: &str)" in provider,
        "profiles_store_tool_slots_not_environments": "pub providers: PerApp<Option<String>>" in profile,
        "deeplink_import_only": 'if path != "/import"' in parser,
        "existing_usage_service_reusable": "pub async fn query_usage(" in read("services/provider/usage.rs"),
        "existing_switch_service_reusable": "pub fn switch(" in provider,
    }
    for name, result in conditions.items():
        check("source_" + name, result, "Static source evidence only; not a compiled CC Switch bridge")
    return subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=cc, text=True).strip()


def live_samples():
    path = Path.home() / ".cc-switch/cc-switch.db"
    connection = sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)
    connection.execute("PRAGMA query_only=ON")
    rows = connection.execute("SELECT app_type,settings_config,meta FROM providers WHERE is_current=1 AND app_type IN ('codex','claude')").fetchall()
    connection.close()
    samples = []
    for app, config_text, meta_text in rows:
        cfg, usage = json.loads(config_text), json.loads(meta_text).get("usage_script", {})
        code = usage.get("code", "")
        # Execute only the request descriptor/extractor in a restricted VM, without host APIs.
        descriptor = subprocess.run(["node", "-e", "const vm=require('node:vm');let s='';process.stdin.on('data',d=>s+=d);process.stdin.on('end',()=>{const o=vm.runInNewContext(s,Object.create(null),{timeout:1000,contextCodeGeneration:{strings:false,wasm:false}});console.log(JSON.stringify(o.request));});"], input=code, text=True, capture_output=True, timeout=5)
        if descriptor.returncode:
            check("live_" + app + "_descriptor", False, "Descriptor parse failed; no request sent")
            continue
        request = json.loads(descriptor.stdout)
        key = usage.get("apiKey") or (cfg.get("auth", {}).get("OPENAI_API_KEY") if app == "codex" else cfg.get("env", {}).get("ANTHROPIC_AUTH_TOKEN") or cfg.get("env", {}).get("ANTHROPIC_API_KEY"))
        base = usage.get("baseUrl") or cfg.get("env", {}).get("ANTHROPIC_BASE_URL")
        if not base and app == "codex":
            import tomllib
            toml = tomllib.loads(cfg.get("config", ""))
            base = toml.get("model_providers", {}).get(toml.get("model_provider"), {}).get("base_url")
        if not key or not base:
            check("live_" + app + "_credentials_resolved", False)
            continue
        url = request["url"].replace("{{baseUrl}}", base.rstrip("/"))
        # Exact allowlist: do not follow redirects or infer additional endpoints.
        if url != "https://xindu.xyz/v1/usage" or request.get("method", "GET") != "GET":
            check("live_" + app + "_allowlisted", False, "Skipped unapproved endpoint")
            continue
        headers = {k: v.replace("{{apiKey}}", key) for k, v in request.get("headers", {}).items()}
        class NoRedirect(urllib.request.HTTPRedirectHandler):
            def redirect_request(self, *args, **kwargs): return None
        try:
            with urllib.request.build_opener(NoRedirect).open(urllib.request.Request(url, headers=headers), timeout=15) as res:
                status, body = res.status, res.read(1_000_001).decode("utf-8")
        except urllib.error.HTTPError as e:
            status, body = e.code, "{}"  # Never persist upstream error bodies.
        except Exception:
            check("live_" + app + "_reachable", False, "Network error; credentials and response omitted")
            continue
        if len(body) > 1_000_000:
            check("live_" + app + "_response_size", False)
            continue
        expected = None
        if status == 200:
            payload = json.dumps({"code": code, "body": body})
            js = "const vm=require('node:vm');let s='';process.stdin.on('data',d=>s+=d);process.stdin.on('end',()=>{const d=JSON.parse(s);const c=vm.createContext({response:JSON.parse(d.body)},{codeGeneration:{strings:false,wasm:false}});vm.runInContext('const descriptor = '+d.code+'; result=descriptor.extractor(response)',c,{timeout:1000});console.log(JSON.stringify(c.result));});"
            extracted = subprocess.run(["node", "-e", js], input=payload, text=True, capture_output=True, timeout=5)
            if extracted.returncode == 0:
                expected = json.loads(extracted.stdout).get("remaining")
            check("live_" + app + "_existing_extractor_numeric", isinstance(expected, (float, int)), "Balance value omitted")
        else:
            check("live_" + app + "_classified_as_query_failure", status in (401, 403, 429), "HTTP " + str(status))
        samples.append(dict(app=app, status=status, body=body, expected=expected))
    return samples


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dotnet", type=Path, required=True)
    parser.add_argument("--cc-source", type=Path, required=True)
    parser.add_argument("--live", action="store_true", help="One GET /v1/usage per current Claude/Codex provider")
    args = parser.parse_args()
    production = [Path.home()/".cc-switch/settings.json", Path.home()/".cc-switch/live-state.json",
                  Path.home()/"AppData/Local/BrimDeck/settings.json"]
    for base in [Path.home(), Path(r"\\wsl.localhost\Ubuntu\home\kdm")]:
        production += [base/".claude/settings.json", base/".codex/config.toml", base/".codex/auth.json"]
    before = stamp(production)
    commit = source_probe(args.cc_source)
    environment_probe()
    samples = live_samples() if args.live else []
    dll = ROOT/"scripts/feasibility/bin/Release/net10.0-windows/QuotaBridgeProbe.dll"
    result = subprocess.run([str(args.dotnet), str(dll)], input=json.dumps(samples), text=True, capture_output=True, timeout=60)
    try:
        core = json.loads(result.stdout.strip().splitlines()[-1])
        for item in core["checks"]: check(item["name"], item["passed"])
    except (ValueError, IndexError, KeyError):
        check("core_probe_executed", False, "Exit " + str(result.returncode) + "; inspect probe build/runtime separately")
    check("core_probe_exit_success", result.returncode == 0)
    check("production_config_files_unchanged", before == stamp(production))
    report = {"cc_source_commit": commit, "checks": CHECKS,
              "live_query_statuses": [{"app": s["app"], "status": s["status"]} for s in samples],
              "limitations": ["No production provider switch", "No compiled CC Switch bridge", "No official login or quota network validation", "No running-session hot reload validation", "Fixture writes are not production config editing logic"]}
    destination = ROOT/".artifacts/feasibility/results.json"
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print("Evidence: " + str(destination))
    return 0 if all(c["passed"] for c in CHECKS) else 1


if __name__ == "__main__":
    raise SystemExit(main())
