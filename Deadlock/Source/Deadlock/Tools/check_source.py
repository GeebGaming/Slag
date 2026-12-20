"""Offline checks for milestone 01. Needs Python 3.9+ and no packages.

Optionally pass --editor-data <path to Unity Editor/Data> and --input-package
<path to the extracted Input System package> for reference and compiler checks.
This does not launch Unity, import assets, resolve packages or build a player.
"""
import argparse
from collections import Counter
import json
import os
from pathlib import Path
import re
import struct
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent.parent
PS = ROOT / "ProjectSettings"
A = ROOT / "Assets"
G = A / "_Game"
GUID = re.compile(r"^guid: ([0-9a-f]{32})$", re.M)
REF = re.compile(r"guid: ([0-9a-f]{32})")

def read(path):
    return path.read_text(encoding="utf-8-sig")

def need(condition, msg):
    if not condition:
        raise SystemExit("FAIL  " + msg)

def field(path, name):
    match = re.search(r"^\s*" + re.escape(name) + r": (.+)$", read(path), re.M)
    need(match, f"{path} missing {name}")
    return match[1].strip()

def refs(value):
    return {v for v in REF.findall(value) if not v.startswith("0" * 16)}

def assembly_definitions():
    # Unity expands TestAssemblies before checking for duplicate references.
    # Compiling C# files directly with Roslyn cannot catch these errors.
    runners = ("UnityEngine.TestRunner", "UnityEditor.TestRunner")
    expected = {"Deadlock.Runtime", "Deadlock.EditTests", "Deadlock.PlayTests"}
    seen = set()
    errors = []
    for path in sorted(G.rglob("*.asmdef")):
        definition = json.loads(read(path))
        name = definition["name"]
        if name in seen:
            errors.append(f"Duplicate assembly name {name}")
        seen.add(name)
        references = list(definition.get("references", []))
        implicit = "TestAssemblies" in definition.get("optionalUnityReferences", [])
        if implicit:
            references.extend(runners)
        duplicates = [ref for ref, count in Counter(references).items() if count > 1]
        if duplicates:
            errors.append(f"{name} has duplicate references: {', '.join(duplicates)}")
        if name in ("Deadlock.EditTests", "Deadlock.PlayTests"):
            editor = name == "Deadlock.EditTests"
            if definition.get("includePlatforms", []) != (["Editor"] if editor else []):
                errors.append(f"{name} has incorrect test platforms")
            if "Deadlock.Runtime" not in references or runners[0] not in references:
                errors.append(f"{name} needs the runtime and Unity Test Runner")
            if not implicit and "nunit.framework.dll" not in definition.get("precompiledReferences", []):
                errors.append(f"{name} needs NUnit")
    if expected - seen:
        errors.append("Missing assemblies: " + ", ".join(sorted(expected - seen)))
    need(not errors, "\n".join(errors))
    print("PASS  Assembly references including implicit Unity test dependencies")

def guid_map():
    result = {}
    for p in A.rglob("*"):
        if p.name.startswith("."):
            continue
        if p.suffix == ".meta":
            need(p.with_suffix("").exists(), f"Orphan metadata {p}")
            continue
        meta = Path(str(p) + ".meta")
        need(meta.exists(), f"Missing metadata for {p}")
        ids = GUID.findall(read(meta))
        need(len(ids) == 1 and ids[0] not in result, f"Invalid or duplicate GUID in {p}")
        result[ids[0]] = p
    print(f"PASS  {len(result)} unique asset and folder identifiers")
    return result

def scenes(assets):
    entries = re.findall(r"  - enabled: 1\s+path: (.+)\s+guid: (\w+)", read(PS / "EditorBuildSettings.asset"))
    expected = ["Bootstrap", "MainMenu", "Arena"]
    need([Path(p).stem for p,_ in entries][:3] == expected, "Scene order")
    for path, guid in entries:
        p = ROOT / path
        need(assets.get(guid) == p, "Scene GUID mismatch for " + path)
        raw = read(p)
        ids = re.findall(r"^--- !u!\d+ &(\-?\d+)", raw, re.M)
        need(len(ids) == len(set(ids)), f"Duplicate local IDs in {p}")
        local = set(re.findall(r"\{fileID: (-?\d+)\}", raw)) - {"0"}
        need(local <= set(ids), f"Broken internal scene links {local - set(ids)} in {p}")
        for component in ["Camera", "Light", "SceneRoots"]:
            need("\n" + component + ":\n" in raw, f"{p} lacks {component}")
    print(f"PASS  {len(entries)} linked scenes, camera and light, internal references and build order")

def rendering(assets):
    rp = G / "Settings/Mobile_RPAsset.asset"
    target = refs(field(PS / "GraphicsSettings.asset","m_CustomRenderPipeline"))
    need(len(target)==1 and assets.get(next(iter(target))) == rp, "Expected mobile URP default")
    quality = read(PS / "QualitySettings.asset")
    need(field(PS / "QualitySettings.asset", "WebGL") == "0", "Web must use first preset")
    need(target == refs(field(PS / "QualitySettings.asset","customRenderPipeline")), "Web pipeline mismatch")
    need("name: Mobile" in quality.split("name: PC")[0], "Mobile preset missing")
    need(float(field(rp, "m_RenderScale")) <= 1 and field(rp,"m_SupportsHDR") == "0", "Unexpected render costs")
    renderer = G / "Settings/Mobile_Renderer.asset"
    need(renderer in [assets.get(k) for k in refs(read(rp))], "Broken renderer reference")
    need(field(PS / "ProjectSettings.asset", "webGLThreadsSupport") == "0", "Unexpected worker threads")
    print("PASS  Web preset, URP pipeline, renderer, image scale and HDR")

def controls(assets):
    actions = G / "Settings/InputSystem_Actions.inputactions"
    need(field(PS / "ProjectSettings.asset","activeInputHandler")=="1", "Wrong input backend")
    need(actions in [assets.get(k) for k in refs(read(PS / "EditorBuildSettings.asset"))], "Input settings")
    ui = next(m for m in json.loads(read(actions))["maps"] if m["name"]=="UI")
    for command in ["Point","Click"]:
        paths = [b["path"].lower() for b in ui["bindings"] if b["action"] == command]
        for device in ["<mouse>", "<touchscreen>"]:
            need(any(device in path for path in paths), f"Missing {device} {command}")
    tmp = A / "TextMesh Pro/Resources/TMP Settings.asset"
    font = refs(field(tmp,"m_defaultFontAsset"))
    need(len(font)==1 and next(iter(font)) in assets, "Default font link")
    print("PASS  Input System, UI pointer bindings for mouse and touch, TMP and font references")

def collisions():
    names = read(PS / "TagManager.asset").split("  layers:\n")[1].split("  m_SortingLayers:")[0]
    layers = [s.strip(" -") for s in names.splitlines()]
    need(len(layers) == 32 and layers[8:15] == "Ground Cover Vehicle Projectile Pickup Wreck Decoration".split(), "Layer layout")
    matrix = struct.unpack("<32I", bytes.fromhex(field(PS / "DynamicsManager.asset","m_LayerCollisionMatrix")))
    for i in range(32):
        for j in range(32):
            pair = {layers[i],layers[j]}
            expected = ("Decoration" not in pair and pair != {"Projectile"}
                        and ("Pickup" not in pair or "Vehicle" in pair))
            need(bool(matrix[i] & 1<<j)==expected, f"Collision rule {i} x {j}")
    print("PASS  32 layer slots and all 1,024 collision matrix entries")

def dependencies(data, inputs, assets):
    packages = data / "Resources/PackageManager/BuiltInPackages"
    dependencies = json.loads(read(ROOT / "Packages/manifest.json"))["dependencies"]
    roots = []
    for name, version in dependencies.items():
        folder = inputs if name=="com.unity.inputsystem" else packages / name
        need(folder and (folder / "package.json").exists(), f"Provide package {name}")
        package = json.loads(read(folder / "package.json"))
        need((name,version)==(package["name"],package["version"]), f"{name} version mismatch")
        roots.append(folder)
    need((data / "PlaybackEngines/WebGLSupport/UnityEditor.WebGL.Extensions.dll").exists(), "Missing Web support")
    print(f"PASS  Web extension and {len(roots)} direct package versions")
    known = set(assets)
    for p in roots+[packages / "com.unity.render-pipelines.core", packages / "com.unity.shadergraph"]:
        for meta in p.rglob("*.meta"):
            with meta.open("rb") as stream:
                known.update(GUID.findall(stream.read(160).decode("utf-8",errors="ignore")))
    missing = {}
    for p in list(A.rglob("*")) + list(PS.glob("*.asset")):
        if p.suffix not in (".unity",".asset",".mat",".meta"):continue
        unknown = refs(read(p)) - known
        if unknown:missing[str(p.relative_to(ROOT))] = sorted(unknown)
    need(not missing, "Unresolved external asset IDs " + str(missing))
    print("PASS  External asset identifiers matched to project or package metadata")

def compile_editor(data):
    suffix = ".exe" if os.name == "nt" else ""
    cmd = [data / ("NetCoreRuntime/dotnet"+suffix), data / "DotNetSdkRoslyn/csc.dll",
           "-nologo","-nostdlib","-target:library","-langversion:9","-warnaserror",
           "-define:UNITY_EDITOR,UNITY_WEBGL,ENABLE_INPUT_SYSTEM,UNITY_6000_3_OR_NEWER"]
    for folder, pattern in [("NetStandard/ref/2.1.0","*.dll"),
         ("NetStandard/compat/2.1.0/shims/netfx","*.dll"),
         ("NetStandard/compat/2.1.0/shims/netstandard","*.dll"),
         ("Managed/UnityEngine","UnityEditor.*.dll"), ("Managed/UnityEngine","UnityEngine.*.dll")]:
        cmd.extend("-r:"+str(p) for p in sorted((data / folder).glob(pattern)))
    with TemporaryDirectory() as tmp:
        # A response file keeps paths with spaces and long Windows command lines valid.
        response = Path(tmp) / "compiler.rsp"
        response.write_text("\n".join('"'+a+'"' for a in cmd[3:] + ["-out:" + str(Path(tmp)/"Check.dll"),
                        str(G / "Editor/FoundationCheck.cs")]),encoding="utf-8")
        subprocess.run(cmd[:3] + ["-noconfig", "@"+str(response)],check=True)
    print("PASS  FoundationCheck.cs compiled with Unity Roslyn against Editor modules")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--editor-data",type=Path)
    parser.add_argument("--input-package",type=Path)
    args = parser.parse_args()
    assembly_definitions()
    assets = guid_map()
    scenes(assets)
    rendering(assets)
    controls(assets)
    collisions()
    if args.editor_data:
        data = args.editor_data.resolve()
        if args.input_package:dependencies(data,args.input_package.resolve(),assets)
        compile_editor(data)
    print("Source checks complete. Unity import and runtime validation are separate.")
