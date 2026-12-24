#!/usr/bin/env bash
# Build and verify exactly the two reusable libraries. No publish command.
set -euo pipefail
if [[ $# != 3 ]]; then echo "Usage: pack-libraries.sh VERSION SOURCE_COMMIT NEW_OUTPUT_DIRECTORY" >&2; exit 2; fi
version=$1
expected=$2
output=$3
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[a-z0-9]+(\.[a-z0-9]+)*)?$ ]] || { echo "Invalid package version" >&2; exit 2; }
[[ "$expected" =~ ^[0-9a-f]{40}$ ]] || { echo "Expected exact source SHA" >&2; exit 2; }
cd "$(dirname "$0")/.."
[[ "$(git rev-parse HEAD)" == "$expected" && -z "$(git status --porcelain --untracked-files=normal)" ]] || { echo "Checkout must be exact and clean" >&2; exit 2; }
[[ ! -e "$output" ]] || { echo "Use a new output directory" >&2; exit 2; }
mkdir -p "$output"
output=$(cd "$output" && pwd)
mkdir "$output/packages"
dotnet_cmd=${DOTNET_EXE:-dotnet}
dependency_source=${NUGET_DEPENDENCY_SOURCE:-https://api.nuget.org/v3/index.json}
properties=(-p:Version="$version" -p:PackageVersion="$version" -p:RepositoryCommit="$expected" -p:ContinuousIntegrationBuild=true)
restore=(--source "$dependency_source" -m:1 -nodeReuse:false)
build_flags=(-m:1 -nodeReuse:false -p:UseSharedCompilation=false)
# Offline fixture use only; normal preview keeps NuGet auditing enabled.
if [[ "${NUGET_OFFLINE_FIXTURE:-0}" == 1 ]]; then
    restore+=(-p:NuGetAudit=false --ignore-failed-sources)
    build_flags+=(-p:EnableSourceControlManagerQueries=false -p:EnableSourceLink=false)
fi
test_project=tests/Niobium.AI.OpenAI.Tests/Niobium.AI.OpenAI.Tests.csproj
"$dotnet_cmd" restore "$test_project" "${restore[@]}" "${properties[@]}"
"$dotnet_cmd" build "$test_project" --configuration Release --no-restore "${build_flags[@]}" "${properties[@]}"
"$dotnet_cmd" tests/Niobium.AI.OpenAI.Tests/bin/Release/net10.0/Niobium.AI.OpenAI.Tests.dll --minimum-expected-tests 5 --output Detailed
for p in Niobium.AI Niobium.AI.OpenAI; do
    "$dotnet_cmd" pack "src/$p/$p.csproj" --configuration Release --no-build --no-restore "${build_flags[@]}" "${properties[@]}" --output "$output/packages"
done
python3 scripts/verify-library-packages.py "$version" "$output/packages" "$expected" > "$output/receipt.json"
# Isolated local source mapping: the package pair must resolve solely from the
# freshly verified local output, not a same-ID package from another feed.
python3 - "$output" "$dependency_source" <<'PY'
import sys, xml.etree.ElementTree as ET
from pathlib import Path
out, source = sys.argv[1:]
root = ET.Element("configuration")
sources = ET.SubElement(root,"packageSources")
ET.SubElement(sources,"clear")
ET.SubElement(sources,"add",key="selected-libraries",value=str(Path(out)/"packages"))
ET.SubElement(sources,"add",key="dependencies",value=source)
mappings=ET.SubElement(root,"packageSourceMapping")
local=ET.SubElement(mappings,"packageSource",key="selected-libraries")
for id in ("Niobium.AI","Niobium.AI.OpenAI"):
    ET.SubElement(local,"package",pattern=id)
dependencies=ET.SubElement(mappings,"packageSource",key="dependencies")
ET.SubElement(dependencies,"package",pattern="*")
ET.ElementTree(root).write(Path(out)/"NuGet.Config",encoding="utf-8",xml_declaration=True)
PY
# Copy the consumer outside the checkout; no project reference and no
# previously populated global package cache can satisfy these two IDs.
cp -r tests/Niobium.AI.PackageConsumer "$output/consumer"
consumer="$output/consumer/Niobium.AI.PackageConsumer.csproj"
consumer_properties=(-p:LibraryPackageVersion="$version")
consumer_restore=(--configfile "$output/NuGet.Config" --packages "$output/consumer-cache" -m:1 -nodeReuse:false)
if [[ "${NUGET_OFFLINE_FIXTURE:-0}" == 1 ]]; then consumer_restore+=(-p:NuGetAudit=false --ignore-failed-sources); fi
"$dotnet_cmd" restore "$consumer" "${consumer_restore[@]}" "${consumer_properties[@]}"
"$dotnet_cmd" build "$consumer" --configuration Release --no-restore "${build_flags[@]}" "${consumer_properties[@]}"
"$dotnet_cmd" "$output/consumer/bin/Release/net10.0/Niobium.AI.PackageConsumer.dll"
python3 - "$output" "$version" <<'PYTHON'
import json,sys
from pathlib import Path
out, version = Path(sys.argv[1]), sys.argv[2]
assets = json.loads((out/"consumer/obj/project.assets.json").read_text())
libraries = assets["libraries"]
ids = ("Niobium.AI", "Niobium.AI.OpenAI")
for package in ids:
    assert libraries[f"{package}/{version}"]["type"] == "package"
    metadata = json.loads((out/"consumer-cache"/package.lower()/version/".nupkg.metadata").read_text())
    assert Path(metadata["source"]).resolve() == (out/"packages").resolve()
receipt_path = out/"receipt.json"
receipt = json.loads(receipt_path.read_text())
receipt["consumer"] = {"packageOnly": True, "selectedSource": "verified local packages",
                       "packageCount": len(libraries), "syntheticStructuredResponse": "passed",
                       "adapterFixtureTests": 5}
receipt_path.write_text(json.dumps(receipt,indent=2,sort_keys=True)+"\n")
PYTHON
