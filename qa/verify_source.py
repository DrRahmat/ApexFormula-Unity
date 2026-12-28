"""Static source integration checks. This is not a Unity build or play-test.

Install pinned dev-only parsers in an isolated environment, then run:
    python -m pip install tree-sitter==0.25.2 tree-sitter-c-sharp==0.23.1
    python qa/verify_source.py
"""
from pathlib import Path
import json
from tree_sitter import Language, Parser
import tree_sitter_c_sharp

ROOT = Path(__file__).resolve().parents[1]
parser = Parser(Language(tree_sitter_c_sharp.language()))
files = sorted((ROOT / 'Assets').rglob('*.cs'))
for src in files:
    tree = parser.parse(src.read_bytes())
    if tree.root_node.has_error:
        raise AssertionError(f'C# syntax error in {src.relative_to(ROOT)}')

ui = (ROOT / 'Assets/Scripts/UI/GameUI.cs').read_text()
game = (ROOT / 'Assets/Scripts/Gameplay/RaceGame.cs').read_text()
save = (ROOT / 'Assets/Scripts/Core/SaveData.cs').read_text()
hold = (ROOT / 'Assets/Scripts/UI/HoldInput.cs').read_text()
fx = (ROOT / 'Assets/Scripts/Graphics/ApexGraphics.cs').read_text()
# These are source wiring regression checks, not behavioral assertions.
assert 'game.EndHighlightReplay();' in ui and 'Phase = RacePhase.Finished;' in game
assert 'game.ReplayProgress' in ui and 'replayButton.interactable = game.HasReplay' in ui
assert 'photoCapturePending' in ui and 'game.PhotoCaptureInProgress' in ui
assert game.index('File.WriteAllBytes(fullPath, texture.EncodeToPNG())') < game.index('SaveData.PhotosTaken++')
assert 'SaveData.ReducedMotion' in ui and 'SaveData.ReducedMotion' in game and 'SaveData.ReducedMotion' in fx
assert 'reduced_motion' in save
assert 'Game.GetDailySettings' in ui and 'GetDailySettings(out circuitIdx, out rain, out compound)' in game
assert 'tyreButton.interactable = !daily' in ui
assert 'ResetTouchInputs();' in game and 'OnApplicationFocus' in hold and 'OnDisable() => Release()' in hold
assert 'pointer == e.pointerId' in hold
assert 'ReportMissionProgress(pos, maxRaceCombo, Mode)' in game
assert game.index('UpdatePositions();\n            if (lapFinishPending)') < game.index('FinishRace(null);', game.index('UpdatePositions();\n            if (lapFinishPending)'))
assert 'RecordTimeTrialBestLap(CircuitIndex, lapTime)' in game and 'tt_best_lap_' in save
assert 'CultureInfo.InvariantCulture' in game and 'timeTrialLapStarted' in game
assert 'Destroy(minimapTexture)' in ui and 'lastScreenSize' in ui
manifest = json.loads((ROOT / 'Packages/manifest.json').read_text())
assert manifest['dependencies']['com.unity.render-pipelines.universal'] == '14.0.12'
assert '2022.3.62f1' in (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text()
workflow = (ROOT / '.github/workflows/build-unity-android.yml').read_text()
assert 'branches: [ main, master ]' in workflow and 'workflow_dispatch:' in workflow
print(f'PASS: {len(files)} C# files parsed; static feature wiring and workflow branch checks passed.')
print('NOT TESTED: Unity compilation, scene runtime, Android install, actual frame rate or visual QA.')
