"""Private snapshot and reversible migration rehearsal; never writes source data."""
import argparse
import hashlib
import json
import shutil
import sqlite3
import stat
from contextlib import closing
from pathlib import Path
from urllib.parse import quote


def digest(path):
    result = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            result.update(block)
    return result.hexdigest()


def clone_database(source, target):
    target.parent.mkdir(parents=True, exist_ok=True)
    with closing(sqlite3.connect('file:' + quote(source.as_posix(), safe='/:') + '?mode=ro', uri=True)) as original:
        with closing(sqlite3.connect(target)) as copied:
            original.backup(copied)
            copied.commit()
            copied.execute('pragma journal_mode=delete')
            if copied.execute('pragma integrity_check').fetchone()[0] != 'ok':
                raise RuntimeError('Database snapshot integrity check failed')


def copy_tree(source, target, skip=()):
    if not source.is_dir():
        raise RuntimeError('Required source directory is missing')
    target.mkdir(parents=True, exist_ok=False)
    for item in source.iterdir():
        if item.name in skip or item.name.endswith(('-wal', '-shm')):
            continue
        if item.is_symlink() or getattr(item.lstat(), 'st_file_attributes', 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            raise RuntimeError('Linked application data needs explicit migration')
        destination = target / item.name
        if item.is_dir():
            copy_tree(item, destination)
        elif item.suffix in ('.db', '.sqlite'):
            clone_database(item, destination)
        else:
            shutil.copy2(item, destination)


def same_tree(left, right):
    def files(root):
        return {str(path.relative_to(root)): digest(path) for path in root.rglob('*') if path.is_file()}
    if files(left) != files(right):
        raise RuntimeError('Backup/restore rehearsal differs')


def prepare(root, user):
    if not root.is_dir() or list(root.iterdir()):
        raise RuntimeError('Use a precreated empty private backup directory')
    cc = user / '.cc-switch'
    local = user / 'AppData/Local/BrimDeck'
    places = json.loads((local / 'data-location.json').read_text(encoding='utf-8-sig')) if (local / 'data-location.json').exists() else {}
    actual = Path(places.get('root') or places.get('Root') or local)
    if places.get('parts') or places.get('Parts'):
        raise RuntimeError('Per-part moved directories require explicit migration')
    snapshot = root / 'snapshot'
    snapshot.mkdir()
    copy_tree(cc, snapshot / 'cc-switch', skip=('logs', 'backups', 'brimdeck-bridge.json'))
    copy_tree(local, snapshot / 'brimdeck-default', skip=('weather-cache',))
    copy_tree(actual, snapshot / 'brimdeck-actual', skip=('weather-cache', 'update-state.json'))
    app_paths = user / 'AppData/Roaming/com.ccswitch.desktop/app_paths.json'
    if app_paths.exists():
        shutil.copy2(app_paths, snapshot / 'cc-switch-app-paths.json')
        override = json.loads(app_paths.read_text(encoding='utf-8-sig')).get('app_config_dir_override')
        if override and Path(override).resolve() != cc.resolve():
            raise RuntimeError('CC Switch custom data directory needs explicit migration')
    settings = json.loads((snapshot / 'cc-switch/settings.json').read_text(encoding='utf-8-sig'))
    ownership = {}
    for tool in ('claude', 'codex'):
        value = settings.get(tool + 'ConfigDir') or str(user / ('.' + tool))
        folder = Path(value)
        ownership[tool] = 'wsl' if value.lower().startswith(('\\\\wsl.localhost\\', '\\\\wsl$\\')) else 'windows'
        files = ('settings.json', '.credentials.json') if tool == 'claude' else ('config.toml', 'auth.json')
        for environment, directory in (('windows', user / ('.' + tool)), (ownership[tool], folder)):
            for name in files:
                source = directory / name
                if source.is_file():
                    target = snapshot / 'clients' / environment / tool / name
                    target.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(source, target)
    staging = root / 'rehearsal'
    shutil.copytree(snapshot / 'cc-switch', staging / 'cc-switch')
    shutil.copytree(snapshot / 'brimdeck-actual', staging / 'brimdeck')
    # The moved-location file must never point a custom copy back at the original.
    (staging / 'brimdeck/data-location.json').unlink(missing_ok=True)
    cc_settings = json.loads((staging / 'cc-switch/settings.json').read_text(encoding='utf-8-sig'))
    cc_settings['autoUpdateEnabled'] = False
    cc_settings['officialQuotaManualOnly'] = True
    (staging / 'cc-switch/settings.json').write_text(json.dumps(cc_settings, ensure_ascii=False, indent=2), encoding='utf-8')
    db = staging / 'cc-switch/cc-switch.db'
    with closing(sqlite3.connect('file:' + quote(db.as_posix(), safe='/:') + '?mode=ro&immutable=1', uri=True)) as connection:
        tables = {row[0] for row in connection.execute("select name from sqlite_master where type='table'")}
        if 'providers' not in tables:
            raise RuntimeError('Provider table missing')
        columns = {row[1] for row in connection.execute('pragma table_info(providers)')}
        app_column = 'app_type' if 'app_type' in columns else 'appType'
        counts = dict(connection.execute(f'select {app_column},count(*) from providers group by {app_column}'))
    if digest(snapshot / 'cc-switch/cc-switch.db') != digest(db):
        raise RuntimeError('Migration unexpectedly modified provider database')
    restored = root / 'restore-rehearsal'
    shutil.copytree(snapshot / 'cc-switch', restored / 'cc-switch')
    shutil.copytree(snapshot / 'brimdeck-actual', restored / 'brimdeck')
    same_tree(snapshot / 'cc-switch', restored / 'cc-switch')
    same_tree(snapshot / 'brimdeck-actual', restored / 'brimdeck')
    private = {
        'version': 1, 'ccSwitchSource': str(cc), 'brimDeckDefault': str(local), 'brimDeckActual': str(actual),
        'legacyOwnership': ownership,
        'files': {str(path.relative_to(snapshot)): digest(path) for path in snapshot.rglob('*') if path.is_file()},
    }
    (root / 'private-manifest.json').write_text(json.dumps(private, indent=2), encoding='utf-8')
    (root / '.relay-backup-owned').write_text('relay-backup-v1', encoding='utf-8')
    return {
        'sourceWritten': False, 'liveKeysSwitched': False, 'sqliteOnlineBackup': True, 'sqliteIntegrity': True,
        'legacyOwnership': ownership, 'providerCounts': counts, 'brimDeckMovedDataIncluded': actual != local,
        'backupFiles': len(private['files']), 'restoreRehearsalIdentical': True, 'providerDatabasePreserved': True,
        'windowsCurrentNotInferredFromWsl': True, 'brimDeckDisplayListNotAutoPopulated': True,
        'note': 'Private source snapshots remain outside both repositories; no credentials in this report.'
    }


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--root', required=True, type=Path)
    parser.add_argument('--user', required=True, type=Path)
    parser.add_argument('--summary', required=True, type=Path)
    args = parser.parse_args()
    result = prepare(args.root, args.user)
    args.summary.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps(result, ensure_ascii=False))
