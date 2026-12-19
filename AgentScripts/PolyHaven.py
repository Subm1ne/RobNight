"""Download Poly Haven CC0 textures (2K) and pack URP metallic/smoothness maps.
Usage: python -P -E AgentScripts/PolyHaven.py <out_dir> <id> [<id> ...]"""
import json, os, sys, urllib.request
from PIL import Image, ImageOps

UA = {"User-Agent": "RobNight-asset-fetch"}
MAPS = {"Diffuse": "albedo", "nor_gl": "normal", "Rough": "rough", "AO": "ao"}

def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=UA)).read()

def fetch(out_dir, asset_id, res="2k"):
    files = json.loads(get(f"https://api.polyhaven.com/files/{asset_id}"))
    d = os.path.join(out_dir, asset_id); os.makedirs(d, exist_ok=True)
    got = {}
    for key, name in MAPS.items():
        if key not in files: continue
        entry = files[key][res]["jpg"]
        path = os.path.join(d, f"{asset_id}_{name}.jpg")
        if not os.path.exists(path): open(path, "wb").write(get(entry["url"]))
        got[name] = path
    if "rough" in got:  # URP Lit: smoothness in metallic map alpha
        rough = Image.open(got["rough"]).convert("L")
        ms = Image.merge("RGBA", (Image.new("L", rough.size, 0),) * 3 + (ImageOps.invert(rough),))
        ms.save(os.path.join(d, f"{asset_id}_ms.png"))
        os.remove(got["rough"])
    return sorted(os.listdir(d))

if __name__ == "__main__":
    out = sys.argv[1]
    for a in sys.argv[2:]: print(a, fetch(out, a))
