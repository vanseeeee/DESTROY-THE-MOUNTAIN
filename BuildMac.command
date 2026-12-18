#!/bin/bash
# Works with macOS system Bash 3.2 and paths containing spaces.
set -eu
cd "$(dirname "$0")"
if [[ $(uname -s) != Darwin ]]; then echo "Запусти BuildMac.command на Mac." >&2; exit 1; fi

if [[ -z ${UNITY_EXE:-} ]]; then
    for editor in /Applications/Unity/Hub/Editor/6000.6.*/Unity.app/Contents/MacOS/Unity; do
        [[ -x "$editor" ]] || continue
        if [[ -z ${UNITY_EXE:-} || "$editor" -nt "$UNITY_EXE" ]]; then UNITY_EXE="$editor"; fi
    done
fi
if [[ ! -x ${UNITY_EXE:-} ]]; then
    echo "Установи Unity 6000.6.x через Hub или укажи UNITY_EXE." >&2
    exit 1
fi

mkdir -p Builds
export DTM_BUILD_ID="$(date +%Y%m%d%H%M%S)$$"
folder="Builds/macOS-arm64-$DTM_BUILD_ID"
zip="Builds/DestroyTheMountain-macOS-arm64-$DTM_BUILD_ID.zip"
log="$PWD/Builds/macOS-$DTM_BUILD_ID.log"
if [[ -e "$folder" || -e "$zip" ]]; then echo "Сборка уже существует." >&2; exit 1; fi
build() {
    "$UNITY_EXE" -batchmode -quit -projectPath "$PWD" -buildTarget StandaloneOSX \
        -executeMethod DestroyTheMountain.Editor.PrototypeLauncher.BuildMacBatch -logFile "$log"
}
echo "Сборка для Apple Silicon. Журнал: $log"
status=0
build || status=$?
if [[ $status == 42 ]]; then
    log="$PWD/Builds/macOS-$DTM_BUILD_ID-restart.log"
    status=0
    build || status=$?
fi
if [[ $status != 0 || ! -s "$zip" || ! -s "$folder/BUILD_OK.txt" || ! -d "$folder/DestroyTheMountain.app" ]]; then
    echo "Не удалось собрать игру. Закрой проект в Unity и проверь $log" >&2
    exit 1
fi
echo "Готово: $PWD/$zip"
open -R "$zip" || true
