# Cooperative Puzzle Solver - Scene Setup Guide

This guide walks through setting up the training scene for the cooperative puzzle solver.

## Scene Creation Steps

### 1. Create New Scene
1. **File > New Scene** (choose "Basic (Built-in)")
2. **File > Save As** → `Assets/Scenes/CoopPuzzleTraining.unity`

---

### 2. Environment Container Setup

Create the main environment parent object:

1. **GameObject > Create Empty** → Rename to `Environment`
2. Add component: `PuzzleEnvironment` (Assets/Scripts/Environment/PuzzleEnvironment.cs)
3. Position: (0, 0, 0)

---

### 3. Arena Floor

1. **GameObject > 3D Object > Plane** → Rename to `ArenaFloor`
2. **Parent to:** `Environment`
3. **Transform:**
   - Position: (0, 0, 0)
   - Scale: (2, 1, 2) — This creates a 20x20 unit floor
4. **Material:** Create a simple floor material (dark gray recommended)

---

### 4. Walls (4 walls forming boundary)

Create 4 cube walls around the arena:

**Wall North:**
- Position: (0, 1.5, 10)
- Scale: (20, 3, 0.5)

**Wall South:**
- Position: (0, 1.5, -10)
- Scale: (20, 3, 0.5)

**Wall East:**
- Position: (10, 1.5, 0)
- Scale: (0.5, 3, 20)

**Wall West:**
- Position: (-10, 1.5, 0)
- Scale: (0.5, 3, 20)

Parent all walls to `Environment`.

---

### 5. Agent Setup (x2)

**For each agent (Agent1 and Agent2):**

1. **GameObject > 3D Object > Capsule** → Rename to `Agent1` / `Agent2`
2. **Parent to:** `Environment`
3. **Transform:**
   - Agent1 Position: (-5, 0.5, -5)
   - Agent2 Position: (5, 0.5, -5)
   - Scale: (1, 1, 1)

4. **Add Components:**
   - `Rigidbody`
     - Mass: 1
     - Drag: 0.5
     - Angular Drag: 0.5
     - Use Gravity: ✓
     - Freeze Rotation: X ✓, Z ✓ (Y unchecked)
   
   - `CoopAgent` (Assets/Scripts/Agents/CoopAgent.cs)
   
   - `Behavior Parameters` (from ML-Agents package)
     - Behavior Name: `CoopPuzzle`
     - Vector Observation Space Size: 22
     - Stacked Vectors: 1
     - Actions:
       - Discrete Branches: 2
       - Branch 0 Size: 3 (none, forward, backward)
       - Branch 1 Size: 3 (none, left, right)
   
   - `Decision Requester`
     - Decision Period: 5
     - Take Actions Between Decisions: ✓

5. **Tag:** Create and assign tag `Agent`

6. **Visual distinction:** Give Agent1 and Agent2 different colored materials

---

### 6. Pressure Plates (x2)

**For each plate (PressurePlate1 and PressurePlate2):**

1. **GameObject > 3D Object > Cube** → Rename to `PressurePlate1` / `PressurePlate2`
2. **Parent to:** `Environment`
3. **Transform:**
   - Plate1 Position: (-5, 0.1, 5)
   - Plate2 Position: (5, 0.1, 5)
   - Scale: (2, 0.2, 2)

4. **Collider:**
   - Box Collider: Is Trigger ✓

5. **Add Component:** `PressurePlate` (Assets/Scripts/Mechanics/PressurePlate.cs)

6. **Material:** Gray material (will change to green when active)

---

### 7. Door

1. **GameObject > 3D Object > Cube** → Rename to `Door`
2. **Parent to:** `Environment`
3. **Transform:**
   - Position: (0, 1.5, 7)
   - Scale: (4, 3, 0.5)

4. **Add Component:** `Door` (Assets/Scripts/Mechanics/Door.cs)
   - Animation Type: Slide
   - Open Offset: (0, 3, 0)
   - Animation Duration: 0.5

5. **Material:** Red material (changes to green when open)

---

### 8. Goal

1. **GameObject > 3D Object > Cube** or **Sphere** → Rename to `Goal`
2. **Parent to:** `Environment`
3. **Transform:**
   - Position: (0, 0.5, 9) — Behind the door
   - Scale: (2, 1, 2)

4. **Collider:**
   - Is Trigger ✓

5. **Add Component:** `Goal` (Assets/Scripts/Mechanics/Goal.cs)

6. **Material:** Gold/Yellow emissive material

---

### 9. Camera Setup

1. Select **Main Camera**
2. **Transform:**
   - Position: (0, 20, 0)
   - Rotation: (90, 0, 0)
3. **Camera Settings:**
   - Projection: Orthographic
   - Size: 12

---

### 10. Lighting

1. Keep or create **Directional Light**
2. Rotation: (50, -30, 0)
3. Intensity: 1

---

### 11. Wire Up References in PuzzleEnvironment

Select the `Environment` GameObject and assign in the `PuzzleEnvironment` component:

- **Agent 1:** Drag Agent1
- **Agent 2:** Drag Agent2
- **Pressure Plate 1:** Drag PressurePlate1
- **Pressure Plate 2:** Drag PressurePlate2
- **Door:** Drag Door
- **Goal:** Drag Goal

---

### 12. Optional: Fall Zone

Create a trigger below the arena to detect if agents fall:

1. **GameObject > 3D Object > Cube** → Rename to `FallZone`
2. Position: (0, -5, 0)
3. Scale: (30, 1, 30)
4. **Collider:** Is Trigger ✓
5. **Tag:** Create and assign tag `FallZone`
6. **Renderer:** Disable or make invisible

---

## Final Scene Hierarchy

```
CoopPuzzleTraining (Scene)
├── Environment (PuzzleEnvironment.cs)
│   ├── Agent1 (CoopAgent.cs, Rigidbody, BehaviorParameters, DecisionRequester)
│   ├── Agent2 (CoopAgent.cs, Rigidbody, BehaviorParameters, DecisionRequester)
│   ├── PressurePlate1 (PressurePlate.cs, BoxCollider trigger)
│   ├── PressurePlate2 (PressurePlate.cs, BoxCollider trigger)
│   ├── Door (Door.cs, BoxCollider)
│   ├── Goal (Goal.cs, Collider trigger)
│   ├── ArenaFloor (Plane)
│   ├── WallNorth
│   ├── WallSouth
│   ├── WallEast
│   └── WallWest
├── FallZone (optional)
├── Main Camera
└── Directional Light
```

---

## Testing Checklist

Before training, verify:

- [ ] Agents have all required components (Rigidbody, CoopAgent, BehaviorParameters, DecisionRequester)
- [ ] Behavior Name matches config: `CoopPuzzle`
- [ ] Observation space is 22
- [ ] Action branches are configured (2 branches, 3 options each)
- [ ] All references are assigned in PuzzleEnvironment
- [ ] Pressure plates have trigger colliders
- [ ] Goal has trigger collider
- [ ] Play mode: agents respond to WASD (Heuristic mode)
- [ ] Pressure plates change color when stepped on
- [ ] Door opens when both plates active

---

## Running Training

**Note**: Python environment setup is required before training. See [TRAINING_SETUP.md](../../TRAINING_SETUP.md) in the project root for detailed instructions.

### Quick Test (Heuristic Mode - No Python Required)

1. Open Unity and load the scene
2. Select Agent1 in Hierarchy
3. In `Behavior Parameters` component:
   - Set Behavior Type: **Heuristic Only**
4. Press Play
5. Control with WASD keys

### Full Training (Python Required)

1. Complete Python environment setup (see TRAINING_SETUP.md)
2. From PowerShell in project root:
   ```powershell
   wsl bash train.sh
   ```
   Or manually:
   ```powershell
   wsl bash -c "cd '/mnt/c/Users/Brandon/AI Agents' && source ml-agents-env/bin/activate && mlagents-learn Assets/Config/CoopPuzzle.yaml --run-id=coop_v1"
   ```
3. Press Play in Unity Editor when prompted
4. Monitor with TensorBoard:
   ```bash
   tensorboard --logdir results
   ```
