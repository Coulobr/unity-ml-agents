# Unity ML-Agents Training Launcher
# Phase 2 - Cooperative Puzzle Solver

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  Unity ML-Agents Training Launcher" -ForegroundColor Cyan
Write-Host "  Cooperative Puzzle Solver - Phase 2" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""

# Configuration
$configPath = "Assets/ML-Agents/config/CoopPuzzle.yaml"
$runId = "coop_phase2_$(Get-Date -Format 'yyyyMMdd_HHmmss')"

# Check if config exists
if (-not (Test-Path $configPath)) {
    Write-Host "❌ Error: Config file not found at $configPath" -ForegroundColor Red
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 1
}

Write-Host "✓ Config file found: $configPath" -ForegroundColor Green
Write-Host "✓ Run ID: $runId" -ForegroundColor Green
Write-Host ""

# Check if mlagents is installed
Write-Host "Checking Python environment..." -ForegroundColor Yellow
$mlagentsCheck = python -m pip show mlagents 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Error: mlagents package not installed!" -ForegroundColor Red
    Write-Host "Install with: pip install mlagents" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 1
}
Write-Host "✓ mlagents package found" -ForegroundColor Green
Write-Host ""

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "TRAINING CHECKLIST - BEFORE STARTING:" -ForegroundColor Yellow
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Unity Editor Configuration:" -ForegroundColor White
Write-Host "  [ ] Both agents have DecisionRequester component (Decision Period: 5)" -ForegroundColor Gray
Write-Host "  [ ] Both agents have BehaviorParameters (Name: CoopPuzzle, Obs: 22)" -ForegroundColor Gray
Write-Host "  [ ] PuzzleEnvironment has all 6 references wired" -ForegroundColor Gray
Write-Host "  [ ] Behavior Type set to 'Default' (not Heuristic Only)" -ForegroundColor Gray
Write-Host "  [ ] Tested in Heuristic mode and agents move correctly" -ForegroundColor Gray
Write-Host ""
Write-Host "Validation:" -ForegroundColor White
Write-Host "  [ ] Open Unity > Tools > ML-Agents > Validate Training Setup" -ForegroundColor Gray
Write-Host "  [ ] All checks show ✓ green checkmarks" -ForegroundColor Gray
Write-Host ""

$response = Read-Host "Have you completed the Unity setup? (y/n)"
if ($response -ne "y" -and $response -ne "Y") {
    Write-Host ""
    Write-Host "Please complete the Unity setup first." -ForegroundColor Yellow
    Write-Host "See UNITY_SETUP_GUIDE.md for detailed instructions." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 0
}

Write-Host ""
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "STARTING TRAINING SERVER" -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Training Configuration:" -ForegroundColor White
Write-Host "  • Config: $configPath" -ForegroundColor Gray
Write-Host "  • Run ID: $runId" -ForegroundColor Gray
Write-Host "  • Results will be saved to: results/$runId/" -ForegroundColor Gray
Write-Host ""
Write-Host "Waiting for Unity connection..." -ForegroundColor Yellow
Write-Host ""
Write-Host "IMPORTANT: After you see 'Listening on port 5004':" -ForegroundColor Yellow
Write-Host "  1. Go to Unity Editor" -ForegroundColor White
Write-Host "  2. Press the PLAY button ▶" -ForegroundColor White
Write-Host "  3. Keep Unity in Play mode during training" -ForegroundColor White
Write-Host ""
Write-Host "Training will start automatically once Unity connects." -ForegroundColor Yellow
Write-Host ""
Write-Host "To stop training: Press Ctrl+C in this terminal" -ForegroundColor Gray
Write-Host ""
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""

# Start training
python -m mlagents-learn $configPath --run-id=$runId --force

Write-Host ""
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Training session ended." -ForegroundColor Yellow
Write-Host ""
Write-Host "To view results with TensorBoard, run:" -ForegroundColor White
Write-Host "  tensorboard --logdir=results" -ForegroundColor Gray
Write-Host ""
Write-Host "Trained models saved to: results/$runId/" -ForegroundColor Gray
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press any key to exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
