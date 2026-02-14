# Prefabs Folder

After setting up GameObjects in the scene, drag them here to create prefabs:

## Recommended Prefabs

1. **CoopAgent.prefab** - The agent with all components configured
   - Rigidbody
   - CoopAgent script
   - BehaviorParameters
   - DecisionRequester
   - Collider

2. **PressurePlate.prefab** - Interactive pressure plate
   - PressurePlate script
   - Trigger collider
   - Material

3. **Door.prefab** - Animated door
   - Door script
   - Collider

4. **Goal.prefab** - Goal zone
   - Goal script
   - Trigger collider

5. **Environment.prefab** (Optional) - Complete environment setup
   - Useful for parallel training with multiple environments

## Creating Prefabs

1. Set up the GameObject in the scene with all components
2. Drag from Hierarchy to this Prefabs folder
3. Choose "Original Prefab" when prompted

## Notes

- Prefabs allow easy duplication for parallel training environments
- Update prefab when making changes to propagate to all instances
