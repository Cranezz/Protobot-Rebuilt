"""Zips the Mac app so it opens on a Mac.

    python -I Tools/Release/zip_mac.py "C:/Dev/ProtobotRebuiltV2/Build/Protobot Mac/Protobot Rebuilt V2.app" OUT.zip

Windows has no file modes, so a zip made here marks every entry as made on MS-DOS. macOS (Archive Utility, unzip)
then ignores the Unix modes stored with the files and unpacks the app's programs without their "executable" flag:
Finder says "The application ... can't be opened" (a Mac player said so on build 124). This writes every entry as made
on Unix (create_system 3) with a real mode: 755 for folders, Mach-O programs/libraries and #! scripts, 644 for the
rest, and each file's own date (folders were 1 Jan 1980).
"""
import os
import sys
import time
import zipfile

MACHO = {b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca", b"\xfe\xed\xfa\xce", b"\xce\xfa\xed\xfe", b"\xfe\xed\xfa\xcf", b"\xcf\xfa\xed\xfe"}


def executable(path):
    with open(path, "rb") as f:
        head = f.read(4)
    return head in MACHO or head[:2] == b"#!"


def entry(name, path, mode):
    t = time.localtime(max(os.path.getmtime(path), 315532800))   # zip dates start in 1980
    info = zipfile.ZipInfo(name, date_time=t[:6])
    info.create_system = 3
    info.external_attr = mode << 16
    if mode & 0o040000:
        info.external_attr |= 0x10   # MS-DOS directory flag too
    return info


def main(app, out):
    app = os.path.abspath(app)
    base = os.path.dirname(app)
    count = programs = 0
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for root, dirs, files in os.walk(app):
            dirs.sort()
            rel = os.path.relpath(root, base).replace(os.sep, "/") + "/"
            z.writestr(entry(rel, root, 0o040755), b"")
            for name in sorted(files):
                path = os.path.join(root, name)
                runs = executable(path)
                programs += runs
                info = entry(rel + name, path, 0o100755 if runs else 0o100644)
                info.compress_type = zipfile.ZIP_DEFLATED
                with open(path, "rb") as f:
                    z.writestr(info, f.read(), compresslevel=9)
                count += 1
    print(f"{out}: {count} files ({programs} executable), {os.path.getsize(out) / 1048576:.0f} MB")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
