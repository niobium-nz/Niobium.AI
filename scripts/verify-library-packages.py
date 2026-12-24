#!/usr/bin/env python3
"""Check exact two-package contents/dependency closure; never upload."""
from pathlib import Path
import hashlib, json, sys, xml.etree.ElementTree as ET, zipfile

def main(version, directory, commit):
    root = Path(directory)
    package_ids = ("Niobium.AI", "Niobium.AI.OpenAI")
    expected = {f"{p}.{version}.nupkg" for p in package_ids}
    if {p.name for p in root.glob("*.nupkg")} != expected:
        raise ValueError("Expected exactly the two selected packages.")
    receipts = []
    for package in package_ids:
        path = root / f"{package}.{version}.nupkg"
        with zipfile.ZipFile(path) as z:
            files = z.namelist()
            permitted = {"[Content_Types].xml", "_rels/.rels", f"{package}.nuspec",
                         f"lib/net10.0/{package}.dll", "LICENSE.md", "README.md"}
            metadata = [f for f in files if f.startswith("package/services/metadata/core-properties/") and f.endswith(".psmdcp")]
            if len(metadata) != 1 or len(set(files)) != len(files) or set(files) != permitted | set(metadata):
                raise ValueError("Unexpected package entry or missing required file.")
            nuspec = ET.fromstring(z.read(f"{package}.nuspec"))
            ns = {"n": nuspec.tag.split("}")[0].strip("{")}
            m = nuspec.find("n:metadata", ns)
            assert m is not None
            if m.findtext("n:id", namespaces=ns) != package or m.findtext("n:version", namespaces=ns) != version:
                raise ValueError("Package identity does not match proposal.")
            if m.findtext("n:license", namespaces=ns) != "LICENSE.md":
                raise ValueError("Missing source license.")
            repo = m.find("n:repository", ns)
            if repo is None or repo.attrib.get("commit") != commit or repo.attrib.get("url") != "https://github.com/niobium-nz/Niobium.AI.git":
                raise ValueError("Package source provenance differs.")
            groups = m.findall("n:dependencies/n:group", ns)
            if len(groups) != 1 or groups[0].attrib.get("targetFramework") != "net10.0":
                raise ValueError("Unexpected package target framework.")
            dependencies = {d.attrib["id"]: d.attrib["version"] for d in groups[0].findall("n:dependency", ns)}
            owned = {k: v for k, v in dependencies.items() if k.startswith("Niobium.")}
            if owned != ({"Niobium.AI": version} if package.endswith(".OpenAI") else {}):
                raise ValueError("Selected package dependency does not match exact release version.")
            receipts.append({"id": package, "version": version, "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                             "entries": sorted(files), "dependencies": dependencies})
    print(json.dumps({"sourceCommit": commit, "packages": receipts}, indent=2, sort_keys=True))

if __name__ == "__main__":
    main(*sys.argv[1:])
