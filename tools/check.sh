#!/usr/bin/env bash
# Compiles the game's scripts in a few seconds without starting Unity. Prints errors, or "ok".
# It needs game/Library from an editor that has opened the project once.
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(sed -n 's/^m_EditorVersion: //p' game/ProjectSettings/ProjectVersion.txt)
data="${UNITY_DATA:-$HOME/Unity/Hub/Editor/$version/Editor/Data}"; [[ -d "$data" ]] || data="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents"
sdk=$(dirname "$(find "$data/DotNetSdk/sdk" -name csc.dll | head -1)"); ref=$(find "$data/DotNetSdk/packs/Microsoft.NETCore.App.Ref" -type d -name 'net1*' | head -1)
rsp=$(mktemp); trap 'rm -f "$rsp"' EXIT
{
  echo "-nologo -target:library -out:/dev/null -langversion:latest -unsafe+ -nostdlib+ -nowarn:CS0649,CS0169,CS0414,CS0618,CS8632,CS1701,CS1702"
  echo "-define:UNITY_7000_0_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_2022_3_OR_NEWER;ENABLE_INPUT_SYSTEM;${DEFINES:-UNITY_EDITOR;UNITY_EDITOR_LINUX}"
  find "$ref" -name '*.dll' | sed 's/.*/-r:"&"/'
  find "$data/Managed/UnityEngine" -name 'UnityEngine*.dll' | sed 's/.*/-r:"&"/'
  for a in Unity.InputSystem Unity.RenderPipelines.Core.Runtime Unity.RenderPipelines.Universal.Runtime Unity.Mathematics Unity.Collections; do [[ -f "game/Library/ScriptAssemblies/$a.dll" ]] && echo "-r:game/Library/ScriptAssemblies/$a.dll"; done
  find game/Assets/Scripts -name '*.cs' ! -name '*.gen.cs' | sed 's/.*/"&"/'
} > "$rsp"
out=$("$data/DotNetSdk/dotnet" exec "$sdk/csc.dll" "@$rsp" | grep -E "error|warning CS" | sort -u | head -60 || true)
if [[ -n "$out" ]]; then echo "$out"; exit 1; else echo ok; fi
