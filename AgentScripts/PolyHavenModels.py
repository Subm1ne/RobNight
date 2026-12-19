# Written with Claude: downloads Poly Haven (CC0) models as glTF with 1k textures into the Unity project.
# Usage: python -P -E AgentScripts/PolyHavenModels.py <out_dir> <id> [<id> ...]
import json, os, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor

UA = {"User-Agent": "RobNight-asset-fetch"}
def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()

def fetch(out, mid, res="1k"):
    files = json.loads(get(f"https://api.polyhaven.com/files/{mid}"))
    g = files["gltf"].get(res) or files["gltf"]["2k"]
    g = g["gltf"]
    dst = os.path.join(out, mid)
    jobs = [(g["url"], os.path.join(dst, os.path.basename(g["url"])))]
    jobs += [(v["url"], os.path.join(dst, *k.split("/"))) for k, v in g.get("include", {}).items()]
    total = 0
    for url, path in jobs:
        if not os.path.exists(path):
            os.makedirs(os.path.dirname(path), exist_ok=True)
            data = get(url); open(path, "wb").write(data)
        total += os.path.getsize(path)
    return mid, total

if __name__ == "__main__":
    out, ids = sys.argv[1], sys.argv[2:]
    with ThreadPoolExecutor(6) as ex:
        for mid, n in ex.map(lambda i: fetch(out, i), ids):
            print(f"{mid} {n / 1e6:.1f} MB")
