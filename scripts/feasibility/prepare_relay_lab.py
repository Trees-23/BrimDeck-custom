"""Prepare synthetic Windows + actual WSL sandbox targets and a review launcher.

Does not read or write application credentials. Existing lab sessions are retained.
"""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import uuid

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--worker', type=Path, required=True)
    args = parser.parse_args()
    out = ROOT / '.artifacts' / 'relay-lab'
    out.mkdir(parents=True, exist_ok=True)
    session = 'brimdeck-lab-' + uuid.uuid4().hex
    windows = out / session
    state = windows / 'state'
    state.mkdir(parents=True)
    linux = '/tmp/' + session
    # --exec prevents the login shell from interpreting code or paths.
    code = "import pathlib;pathlib.Path('" + linux + "').mkdir(mode=0o700)"
    subprocess.run(['wsl.exe', '-d', 'Ubuntu', '--exec', 'python3', '-c', code], check=True, capture_output=True)
    wsl = Path('\\\\wsl.localhost\\Ubuntu' + linux.replace('/', '\\'))
    targets = []
    for env, base in [('windows', windows / 'clients'), ('wsl:Ubuntu:kdm', wsl)]:
        for tool in ['claude', 'codex']:
            path = base / ('.' + tool)
            path.mkdir(parents=True)
            if tool == 'claude':
                (path/'settings.json').write_text(json.dumps({'model': 'original', 'env': {'LAB_KEEP': 'unchanged'}, 'hooks': {'lab': 'preserved'}}, indent=2), encoding='utf-8')
            else:
                (path/'config.toml').write_text('# This comment must survive switches.\nmodel = "original"\n[mcp_servers.keep]\ncommand = "fixture-only"\n', encoding='utf-8')
            targets.append(dict(environment=env, tool=tool, root=str(path)))
    profiles = [dict(id=f'{tool}-{letter}', group='演示中转站', name=f'Key {letter.upper()}', tool=tool,
                     model=f'{tool}-demo-{letter}', endpoint='https://fixture.invalid/v1', key=f'fixture-only-{tool}-{letter}')
                for tool in ['claude', 'codex'] for letter in ['a', 'b']]
    manifest = windows / 'manifest.json'
    manifest.write_text(json.dumps(dict(version=1, mode='sandbox-v1', stateRoot=str(state), targets=targets, profiles=profiles), ensure_ascii=False, indent=2), encoding='utf-8')
    worker = out / 'cc-switch-environment-worker.exe'
    shutil.copy2(args.worker, worker)
    dotnet = ROOT.parent/'.brimdeck-tools/dotnet/dotnet.exe'
    ui = ROOT/'src/BrimDeck/bin/Release/net10.0-windows10.0.22621.0/BrimDeck.dll'
    # Use an explicit windowless PowerShell launcher, without global environment changes.
    def ps(s): return "'" + str(s).replace("'", "''") + "'"
    script = "$p = New-Object System.Diagnostics.ProcessStartInfo\n"
    script += f"$p.FileName = {ps(dotnet)}\n$p.UseShellExecute = $false\n$p.CreateNoWindow = $true\n"
    for value in [ui, '--relay-lab', manifest, worker]:
        script += f"[void]$p.ArgumentList.Add({ps(value)})\n"
    script += '[void][System.Diagnostics.Process]::Start($p)\n'
    launcher = out/'Launch-RelayLab.ps1'
    launcher.write_text(script, encoding='utf-8-sig')
    pwsh = subprocess.check_output(['where.exe', 'pwsh.exe'], text=True).splitlines()[0]
    (out/'启动验收版.cmd').write_text('@echo off\r\n"'+pwsh+'" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "'+str(launcher)+'"\r\n', encoding='utf-8')
    metadata = dict(manifest=str(manifest), worker=str(worker), ui=str(ui), dotnet=str(dotnet), windowsRoot=str(windows), wslRoot=linux)
    (out/'session.json').write_text(json.dumps(metadata, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps(metadata, ensure_ascii=False))


if __name__ == '__main__':
    main()
