"""Refresh a ValueSet file's expansion from VSAC.

Usage: python tools/Vsac/vsac_expand.py <valueset.json> [<manifest>]

  <manifest>  a VSAC release to expand against, e.g. ecqm-update-2025-05-08.
              Leave it out to expand against VSAC's latest code systems.

The request is pinned to the file's own ValueSet.version, so the definition stays
the one the measures were written against. The script pages through VSAC until it
has every concept, and writes the file only if it got all of them, from that
version. The release, when given, is recorded as a "manifest" parameter in
expansion.parameter.

Needs a UMLS API key in UMLS_API_KEY (on Windows, the user environment works too).
"""
import base64, json, os, subprocess, sys, urllib.parse, urllib.request

def api_key():
    key = os.environ.get("UMLS_API_KEY")
    if not key and os.name == "nt":
        key = subprocess.run(
            ["powershell", "-NoProfile", "-c",
             '[Environment]::GetEnvironmentVariable("UMLS_API_KEY","User")'],
            capture_output=True, text=True).stdout.strip()
    if not key:
        sys.exit("UMLS_API_KEY is not set")
    return key

def fetch(oid, version, offset, count, auth, manifest=None):
    params = {"valueSetVersion": version, "offset": offset, "count": count}
    if manifest:
        params["manifest"] = f"http://cts.nlm.nih.gov/fhir/Library/{manifest}"
    q = urllib.parse.urlencode(params)
    url = f"https://cts.nlm.nih.gov/fhir/ValueSet/{oid}/$expand?{q}"
    req = urllib.request.Request(url, headers={"Authorization": auth, "Accept": "application/fhir+json"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return json.load(r)

def main(path, manifest=None):
    with open(path, encoding="utf-8-sig") as f:
        vs = json.load(f)
    oid = vs["url"].rsplit("/", 1)[1]
    version = vs["version"]
    auth = "Basic " + base64.b64encode(f"apikey:{api_key()}".encode()).decode()

    page, contains, offset, total, first = 1000, [], 0, None, None
    while total is None or len(contains) < total:
        res = fetch(oid, version, offset, page, auth, manifest)
        exp = res["expansion"]
        first = first or res
        total = exp["total"]
        batch = exp.get("contains", [])
        if not batch:
            break
        contains += batch
        offset += len(batch)
    if len(contains) != total:
        sys.exit(f"got {len(contains)} of {total} concepts; file left unchanged")
    if first.get("version") != version:
        sys.exit(f"VSAC returned version {first.get('version')}, expected {version}; file left unchanged")

    exp = vs["expansion"]
    exp["identifier"] = first["expansion"].get("identifier", exp.get("identifier"))
    exp["timestamp"] = first["expansion"].get("timestamp", exp.get("timestamp"))
    exp["total"] = total
    exp["offset"] = 0
    exp["parameter"] = [p for p in exp.get("parameter", []) if p.get("name") not in ("count", "offset", "manifest")]
    if manifest:
        exp["parameter"].append({"name": "manifest", "valueUri": f"http://cts.nlm.nih.gov/fhir/Library/{manifest}"})
    if not exp["parameter"]:
        del exp["parameter"]
    exp["contains"] = contains

    with open(path, "w", encoding="utf-8", newline="\r\n") as f:
        json.dump(vs, f, indent=2, ensure_ascii=False)
        f.write("\n")
    print(f"{oid} version {version}{' manifest ' + manifest if manifest else ''}: wrote {total} concepts")

if __name__ == "__main__":
    if not 2 <= len(sys.argv) <= 3:
        sys.exit(__doc__)
    main(*sys.argv[1:])
