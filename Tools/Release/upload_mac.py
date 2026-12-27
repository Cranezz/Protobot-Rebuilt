"""Puts the Mac zip on build N's GitHub release (vpk only uploads the Windows files). A Mac zip already there is replaced.

    python -I Tools/Release/upload_mac.py N [--check]      (--check: looks, uploads nothing)
"""
import json
import os
import sys
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "Bugs"))
import bugs  # noqa: E402

NAME = "ProtobotRebuiltV2-mac.zip"
ZIP = "C:/Dev/ProtobotRebuiltV2/Releases/" + NAME


def main():
    n = int(sys.argv[1])
    release = bugs.gh("GET", f"/repos/{bugs.REPO}/releases/tags/v2.0.0-beta.3.{n}")
    size = os.path.getsize(ZIP)
    windows = f"C:/Dev/ProtobotRebuiltV2/Releases/ProtobotRebuiltV2-2.0.0-beta.3.{n}-full.nupkg"
    if not os.path.exists(windows) or os.path.getmtime(ZIP) < os.path.getmtime(windows):
        sys.exit(f"the Mac zip here is older than build {n}'s Windows package: zip this build's Mac app first (nothing uploaded)")
    old = next((a for a in release["assets"] if a["name"] == NAME), None)
    print(f"build {n}: {NAME} {size / 1e6:.0f} MB here;", f"{old['size'] / 1e6:.0f} MB on the release" if old else "none on the release")
    if "--check" in sys.argv:
        return
    if old:
        bugs.gh("DELETE", f"/repos/{bugs.REPO}/releases/assets/{old['id']}")
    with open(ZIP, "rb") as f:
        req = urllib.request.Request(release["upload_url"].split("{")[0] + "?name=" + NAME, method="POST", data=f, headers={
            "Authorization": "Bearer " + bugs.gh_token(), "Content-Type": "application/zip", "Content-Length": str(size),
            "User-Agent": "protobot-release"})
        with urllib.request.urlopen(req, timeout=3600) as r:
            made = json.loads(r.read())
    if made.get("size") != size:
        sys.exit(f"uploaded {made.get('size')} bytes, expected {size}")
    print("uploaded", made["browser_download_url"])


if __name__ == "__main__":
    main()
