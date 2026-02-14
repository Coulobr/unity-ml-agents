# ML-Agents Training Environment Setup

## Problem
ML-Agents 0.28.0 requires **Python 3.9**, but Ubuntu 24.04 ships with Python 3.12 and Windows has Python 3.13. Direct installation causes dependency conflicts with PyTorch and NumPy.

## Solution: Miniconda in WSL

We'll use **Miniconda** in WSL Ubuntu to create an isolated Python 3.9 environment. Conda handles all dependencies cleanly and is the standard for ML/AI workflows.

---

## Step-by-Step Setup

### 1. Install Miniconda in WSL

Run from **PowerShell**:

```powershell
wsl bash -c "curl -o ~/miniconda.sh https://repo.anaconda.com/miniconda/Miniconda3-latest-Linux-x86_64.sh && bash ~/miniconda.sh -b -p \$HOME/miniconda3 && rm ~/miniconda.sh"
```

### 2. Initialize Conda

```powershell
wsl bash -c "~/miniconda3/bin/conda init bash && source ~/.bashrc"
```

Close and reopen your PowerShell terminal.

### 3. Create Python 3.9 Environment

```powershell
wsl bash -c "conda create -n mlagents python=3.9 -y"
```

### 4. Install ML-Agents

```powershell
wsl bash -c "conda activate mlagents && pip install mlagents==0.28.0 'protobuf<4.0' && conda deactivate"
```

### 5. Verify Installation

```powershell
wsl bash -c "conda activate mlagents && mlagents-learn --help && conda deactivate"
```

You should see ML-Agents help output without errors.

---

## Running Training

### Start Training Session

From **PowerShell** in your project directory:

```powershell
wsl bash -c "cd '/mnt/c/Users/Brandon/AI Agents' && conda activate mlagents && mlagents-learn Assets/Config/CoopPuzzle.yaml --run-id=coop_v1"
```

When prompted **"Start training by pressing the Play button in the Unity Editor"**, switch to Unity and press **Play**.

### Using the Training Script

Alternatively, use the provided `train.sh` script:

```powershell
wsl bash ./train.sh
```

---

## Monitoring Training

### TensorBoard

In a **second PowerShell terminal**:

```powershell
wsl bash -c "cd '/mnt/c/Users/Brandon/AI Agents' && conda activate mlagents && tensorboard --logdir results --host 0.0.0.0"
```

Open browser to: **http://localhost:6006**

Monitor these metrics:
- **Cumulative Reward** - Should increase over time
- **Episode Length** - Should decrease (agents solving faster)
- **Policy Loss** - Should stabilize

### Training Progress

Typical training timeline:
- **0-100k steps**: Random exploration, low rewards
- **100k-500k steps**: Agents learn basic movement, occasional plate activation
- **500k-1M steps**: Consistent plate reaching, beginning coordination
- **1M-2M steps**: Strong cooperation, efficient goal reaching

Training to 2M steps takes approximately **4-6 hours** depending on hardware.

---

## Testing Without Training

You can test your scene immediately using **Heuristic Mode** (no Python required):

1. Open Unity
2. Select **Agent1** in Hierarchy
3. In `Behavior Parameters` component:
   - Set **Behavior Type**: `Heuristic Only`
4. Press **Play**
5. Control with **WASD** keys

This verifies your scene setup works correctly.

---

## Troubleshooting

### `conda: command not found`

**Fix**: Restart your PowerShell terminal after step 2. If still not working:

```powershell
wsl bash -c "~/miniconda3/bin/conda init bash"
```

Then close and reopen PowerShell.

### `mlagents-learn: command not found`

**Fix**: Make sure conda environment is activated:

```powershell
wsl bash -c "conda activate mlagents && which mlagents-learn"
```

Should output: `/home/yourusername/miniconda3/envs/mlagents/bin/mlagents-learn`

### Unity can't connect to Python

**Fix**: 
1. Ensure training command shows "Listening on port 5004"
2. Unity must be in **Play mode** when connecting
3. Check no firewall is blocking port 5004

### Training is very slow in WSL

**Fix**: Edit `Assets/Config/CoopPuzzle.yaml`:

```yaml
engine_settings:
  time_scale: 20  # Speed up simulation
  no_graphics: true  # Disable rendering
```

### NumPy/PyTorch errors

**Fix**: Reinstall with specific versions:

```powershell
wsl bash -c "conda activate mlagents && pip uninstall -y numpy torch mlagents && pip install 'numpy<2.0' 'torch==1.13.1+cpu' -f https://download.pytorch.org/whl/cpu/torch_stable.html && pip install mlagents==0.28.0 'protobuf<4.0'"
```

---

## Quick Command Reference

| Task | Command |
|------|---------|
| Activate environment | `wsl bash -c "conda activate mlagents"` |
| Start training | `wsl bash -c "cd '/mnt/c/Users/Brandon/AI Agents' && conda activate mlagents && mlagents-learn Assets/Config/CoopPuzzle.yaml --run-id=coop_v1"` |
| View TensorBoard | `wsl bash -c "cd '/mnt/c/Users/Brandon/AI Agents' && conda activate mlagents && tensorboard --logdir results"` |
| Check installation | `wsl bash -c "conda activate mlagents && pip list | grep mlagents"` |
| Resume training | Add `--resume` flag to mlagents-learn command |

---

## Current Status

✅ Phase 1 Complete - Scripts created  
✅ Input System fixed  
⏳ **Phase 2 In Progress** - Follow steps above to set up training environment

Once setup is complete, you'll be ready to train your cooperative AI agents!
