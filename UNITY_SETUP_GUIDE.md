# Unity ML-Agents Setup Guide - Phase 2 Training Pipeline

This guide will walk you through configuring your Unity scene to enable training. Complete each step in order.

## Prerequisites
✓ Phase 1 complete (scripts created)  
✓ Python environment set up  
✓ ML-Agents package installed in Unity

---

## Step 1: Add DecisionRequester Components

**CRITICAL**: Agents won't move without this component!

### Agent1 Configuration
1. Select `Environment/Agent1` in Hierarchy
2. Click **Add Component**
3. Search for `Decision Requester`
4. Set **Decision Period** to `5`
   - This means the agent requests a decision every 5 physics steps

### Agent2 Configuration
1. Select `Environment/Agent2` in Hierarchy
2. Click **Add Component**
3. Search for `Decision Requester`
4. Set **Decision Period** to `5`

---

## Step 2: Verify BehaviorParameters Components

Both agents should already have `BehaviorParameters` components. Verify the settings match exactly:

### Agent1 BehaviorParameters
1. Select `Environment/Agent1`
2. Find `Behavior Parameters` component
3. Configure:
   - **Behavior Name**: `CoopPuzzle` (must match YAML exactly)
   - **Vector Observation Space Size**: `22`
   - **Stacked Vectors**: `1`
   - **Actions**:
     - **Space Type**: Discrete
     - **Branches Size**: `2`
     - **Branch 0 Size**: `3` (none, forward, backward)
     - **Branch 1 Size**: `3` (none, left, right)
   - **Model**: None (empty for training)
   - **Inference Device**: CPU
   - **Behavior Type**: Default (for training)
   - **Team ID**: `0`

### Agent2 BehaviorParameters
1. Select `Environment/Agent2`
2. Repeat the exact same configuration as Agent1

---

## Step 3: Verify Agent Components

Each agent needs these components:

### Required Components Checklist
- ✓ `CoopAgent` script
- ✓ `Behavior Parameters`
- ✓ `Decision Requester` (just added)
- ✓ `Rigidbody`
  - **Mass**: 1
  - **Drag**: 0
  - **Angular Drag**: 0.05
  - **Use Gravity**: ✓ (checked)
  - **Is Kinematic**: ✗ (unchecked)
  - **Constraints**: 
    - Freeze Rotation X: ✓
    - Freeze Rotation Z: ✓
- ✓ `Capsule Collider` or `Box Collider`

---

## Step 4: Wire PuzzleEnvironment References

**CRITICAL**: Without these references, agents get zero observations!

1. Select `Environment` GameObject in Hierarchy
2. Find `Puzzle Environment` script component
3. Drag GameObjects to the following fields:

### Agent References
- **Agent 1**: Drag `Agent1` GameObject
- **Agent 2**: Drag `Agent2` GameObject

### Puzzle Element References
- **Pressure Plate 1**: Drag `PressurePlate1` GameObject
- **Pressure Plate 2**: Drag `PressurePlate2` GameObject
- **Door**: Drag `Door` GameObject
- **Goal**: Drag `Goal` GameObject

### Optional Settings (can leave as default)
- **Arena Size**: `(20, 1, 20)` - defines arena bounds
- **Spawn Height**: `0.5` - Y position for agent spawn
- **Max Steps Per Episode**: `5000`
- **Cooperation Hold Duration**: `1.0` seconds

### Reward Settings (leave as default for now)
All reward values are pre-configured in the script.

---

## Step 5: Verify Scene GameObjects

Ensure these GameObjects exist in your scene:

### Required Hierarchy Structure
```
Environment (with PuzzleEnvironment.cs)
├── Agent1 (with CoopAgent.cs, Rigidbody, BehaviorParameters, DecisionRequester)
├── Agent2 (with CoopAgent.cs, Rigidbody, BehaviorParameters, DecisionRequester)
├── PressurePlate1 (with PressurePlate.cs, BoxCollider [isTrigger=true])
├── PressurePlate2 (with PressurePlate.cs, BoxCollider [isTrigger=true])
├── Door (with Door.cs, Collider)
└── Goal (with Goal.cs, Collider [isTrigger=true])
```

### If Missing GameObjects, Create Them:

**Create PressurePlate1:**
1. Right-click `Environment` → 3D Object → Cube
2. Rename to `PressurePlate1`
3. Set Position: `(-5, 0.1, 0)`
4. Set Scale: `(2, 0.2, 2)`
5. Add Component → `PressurePlate` script
6. Select the BoxCollider → check **Is Trigger**

**Create PressurePlate2:**
1. Duplicate `PressurePlate1` (Ctrl+D)
2. Rename to `PressurePlate2`
3. Set Position: `(5, 0.1, 0)`

**Create Door:**
1. Right-click `Environment` → 3D Object → Cube
2. Rename to `Door`
3. Set Position: `(0, 1.5, 8)`
4. Set Scale: `(4, 3, 0.5)`
5. Add Component → `Door` script
6. Leave collider as solid (not trigger)

**Create Goal:**
1. Right-click `Environment` → 3D Object → Cylinder
2. Rename to `Goal`
3. Set Position: `(0, 0.5, 12)`
4. Set Scale: `(2, 0.5, 2)`
5. Add Component → `Goal` script
6. Select the Collider → check **Is Trigger**

**Create Agents (if missing):**
1. Right-click `Environment` → 3D Object → Capsule
2. Rename to `Agent1`
3. Set Position: `(-3, 0.5, -5)`
4. Add Component → `Rigidbody`
5. Add Component → `Behavior Parameters`
6. Add Component → `Decision Requester`
7. Add Component → `CoopAgent` script
8. Duplicate for `Agent2`, set position to `(3, 0.5, -5)`

---

## Step 6: Set Up Tags (if using FallZone)

If you want agents to fail when falling off the platform:

1. Click **Tag** dropdown (top of Inspector) → **Add Tag**
2. Click `+` → Type `FallZone` → Save
3. Create a plane below your arena:
   - Position: `(0, -2, 0)`
   - Scale: `(5, 1, 5)`
   - Add BoxCollider (Is Trigger: ✓)
   - Set Tag to `FallZone`

---

## Step 7: Test Heuristic Mode (Manual Control)

**Before training, verify agents can move!**

1. Select `Agent1` in Hierarchy
2. Find `Behavior Parameters` component
3. Change **Behavior Type** to `Heuristic Only`
4. Press **Play** in Unity
5. Test controls:
   - **W** / **Up Arrow**: Move forward
   - **S** / **Down Arrow**: Move backward
   - **A** / **Left Arrow**: Rotate left
   - **D** / **Right Arrow**: Rotate right
6. Verify:
   - ✓ Agent moves forward/backward
   - ✓ Agent rotates left/right
   - ✓ Pressure plates change color when stepped on
   - ✓ Door opens when both plates active
   - ✓ Episode resets after reaching goal or timeout

7. Stop Play mode
8. **Change Behavior Type back to `Default`** for both agents

---

## Step 8: Launch Training

### Terminal 1 - Start Training Server
```bash
cd "c:\Users\Brandon\AI Agents"
mlagents-learn Assets/ML-Agents/config/CoopPuzzle.yaml --run-id=coop_phase2 --force
```

Wait for this message:
```
[INFO] Listening on port 5004. Start training by pressing the Play button in the Unity Editor.
```

### Terminal 2 - Monitor with TensorBoard (Optional)
```bash
cd "c:\Users\Brandon\AI Agents"
tensorboard --logdir=results
```

Then open http://localhost:6006 in your browser.

### Unity Editor
1. Verify **both agents** have `Behavior Type: Default` (not Heuristic)
2. Press **Play**
3. You should see:
   - Terminal: "Connected to Unity environment..."
   - Unity: Agents moving randomly at first
   - Terminal: Step counter increasing

### Expected Terminal Output
```
INFO:mlagents_envs:
'CoopPuzzle' started successfully!
Step: 1000. Time Elapsed: 12.5 s. Mean Reward: 0.023. Std of Reward: 0.341.
Step: 2000. Time Elapsed: 24.1 s. Mean Reward: 0.045. Std of Reward: 0.398.
```

---

## Step 9: Training Checklist

✓ Agents are moving (not standing still)  
✓ Terminal shows increasing step count  
✓ Agents occasionally activate pressure plates  
✓ Episodes reset automatically  
✓ TensorBoard shows updating graphs (if running)

---

## Troubleshooting

### Agents Don't Move
- [ ] Check `DecisionRequester` is added to both agents
- [ ] Check `Decision Period` is set to 5 (not 0)
- [ ] Check `Behavior Type` is `Default` (not Heuristic Only)
- [ ] Check Rigidbody is not `Is Kinematic`
- [ ] Check all Environment references are wired

### Terminal Not Updating
- [ ] Start `mlagents-learn` command **before** pressing Play
- [ ] Check Unity Console for errors
- [ ] Verify `Behavior Name` is exactly `CoopPuzzle`
- [ ] Check firewall isn't blocking port 5004

### "Vector Observation size mismatch" Error
- [ ] Set `Vector Observation Space Size` to `22` exactly
- [ ] Check CoopAgent.cs CollectObservations adds exactly 22 values

### Agents Spin in Circles
- [ ] Check Rigidbody constraints: Freeze Rotation X and Z
- [ ] Verify rotation is only on Y axis

### Pressure Plates Don't Activate
- [ ] Check PressurePlate colliders have `Is Trigger` checked
- [ ] Check agents have colliders
- [ ] Verify PressurePlate references wired in PuzzleEnvironment

### Door Doesn't Open
- [ ] Check Door reference wired in PuzzleEnvironment
- [ ] Both plates must be active simultaneously
- [ ] Check Unity Console for script errors

---

## Next Steps After Successful Training

1. **Let it run**: Training needs 500k-2M steps (several hours)
2. **Monitor TensorBoard**: Watch cumulative reward increasing
3. **Save checkpoints**: Models auto-save to `results/coop_phase2/`
4. **Test trained model**: 
   - Copy `CoopPuzzle.onnx` from results folder
   - Drag to BehaviorParameters `Model` field
   - Set `Behavior Type` to `Inference Only`
   - Press Play to see trained behavior

---

## Quick Reference - Required Configuration

| Component | GameObject | Settings |
|-----------|-----------|----------|
| DecisionRequester | Agent1, Agent2 | Decision Period: 5 |
| BehaviorParameters | Agent1, Agent2 | Name: CoopPuzzle, Obs: 22, Discrete: [3,3] |
| PuzzleEnvironment | Environment | Wire all 6 references |
| PressurePlate | PressurePlate1/2 | BoxCollider isTrigger: ✓ |
| Goal | Goal | Collider isTrigger: ✓ |

---

**Ready to train!** Follow Step 8 to launch training.
