"""Build the offline x64 Electron distribution from the single-file WebGL player."""
import argparse
import hashlib
import json
import shutil
import struct
import urllib.request
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
VERSION = '45.8.2'
ARCHIVE = f'electron-v{VERSION}-win32-x64.zip'
URL = f'https://github.com/electron/electron/releases/download/v{VERSION}/{ARCHIVE}'
SHA256 = '995589212d0daceb6e37e828dcc565765c343aba9bf2b7acbc4f912c8b1be3b3'


def digest(path):
    sha = hashlib.sha256()
    with path.open('rb') as stream:
        for data in iter(lambda: stream.read(1024 * 1024), b''):
            sha.update(data)
    return sha.hexdigest()


def prepare(work):
    work.mkdir(parents=True, exist_ok=True)
    archive = work / ARCHIVE
    if not archive.is_file():
        partial = archive.with_suffix('.part')
        print('Downloading Electron', VERSION, flush=True)
        with urllib.request.urlopen(URL, timeout=180) as response, partial.open('wb') as destination:
            shutil.copyfileobj(response, destination)
        if digest(partial) != SHA256:
            raise ValueError('Electron release checksum mismatch')
        partial.replace(archive)
    if digest(archive) != SHA256:
        raise ValueError('Unexpected Electron ZIP in ' + str(work))
    print('Verified Electron x64 release', VERSION, flush=True)
    runtime = work / 'Deadlock'
    with zipfile.ZipFile(archive) as src:
        for entry in src.infolist():
            if entry.is_dir() or entry.filename == 'resources/default_app.asar':
                continue
            path = runtime / ('Deadlock.exe' if entry.filename == 'electron.exe' else entry.filename)
            path.parent.mkdir(parents=True, exist_ok=True)
            with src.open(entry) as source, path.open('wb') as dest:
                shutil.copyfileobj(source, dest, 1024 * 1024)
    if (runtime / 'resources/default_app.asar').exists() or (runtime / 'resources/app.asar').exists():
        raise ValueError('Choose a clean work folder without an old application')
    return runtime


def install(runtime, html):
    app = runtime / 'resources' / 'app'
    app.mkdir(parents=True, exist_ok=True)
    for item in ('package.json', 'main.cjs', 'deadlock.ico'):
        shutil.copyfile(HERE / item, app / item)
    shutil.copyfile(HERE / 'PLAY.txt', runtime / 'PLAY.txt')
    shutil.copyfile(html, app / 'index.html')
    for note in html.parent.iterdir():
        if note.is_file() and note.suffix.lower() in ('.txt', '.md'):
            shutil.copyfile(note, app / note.name)
    return app


def verify(runtime, app, html):
    # Verify the PE header for an x64 GUI application and the complete local entry point.
    with (runtime / 'Deadlock.exe').open('rb') as binary:
        if binary.read(2) != b'MZ':
            raise ValueError('Unexpected Windows binary')
        binary.seek(0x3C)
        binary.seek(struct.unpack('<I', binary.read(4))[0])
        header = binary.read(96)
        if (header[:6] != b'PE\0\0\x64\x86' or struct.unpack_from('<H', header, 24)[0] != 0x20B
                or struct.unpack_from('<H', header, 24 + 68)[0] != 2):
            raise ValueError('Expected Windows x64 GUI executable')
    main = json.loads((app / 'package.json').read_text(encoding='utf-8'))['main']
    if (app / main).read_bytes() != (HERE / 'main.cjs').read_bytes():
        raise ValueError('Unexpected desktop shell')
    if digest(app / 'index.html') != digest(html):
        raise ValueError('Game file mismatch')
    for file in ('LICENSE', 'LICENSES.chromium.html', 'resources.pak', 'icudtl.dat',
                 'locales/en-US.pak', 'v8_context_snapshot.bin', 'electron_wer.dll'):
        if not (runtime / file).is_file():
            raise ValueError('Missing ' + file)
    print('Verified x64 GUI executable, bundled engine and game', digest(html), flush=True)


def package(runtime, dest):
    dest.parent.mkdir(parents=True, exist_ok=True)
    if runtime in dest.resolve().parents:
        raise ValueError('Choose a ZIP location outside the app directory')
    with zipfile.ZipFile(dest, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as bundle:
        for path in sorted(runtime.rglob('*')):
            if path.is_file():
                bundle.write(path, path.relative_to(runtime.parent).as_posix())
    with zipfile.ZipFile(dest) as bundle:
        bad = bundle.testzip()
        if bad:
            raise ValueError('ZIP verification failed for ' + bad)
        bundle.getinfo('Deadlock/Deadlock.exe')
        bundle.getinfo('Deadlock/resources/app/index.html')
    print('Verified', dest, dest.stat().st_size, 'bytes')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--work', type=Path, default=HERE.parent / 'build' / 'windows')
    parser.add_argument('--html', type=Path, default=HERE.parent / 'dist' / 'index.html')
    parser.add_argument('--zip', type=Path)
    args = parser.parse_args()
    if not args.html.is_file() or not args.html.stat().st_size:
        parser.error('Build the single-file WebGL game before packaging.')
    runtime = prepare(args.work)
    app = install(runtime, args.html)
    verify(runtime, app, args.html)
    if args.zip:
        package(runtime, args.zip)
