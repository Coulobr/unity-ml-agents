#!/bin/bash

# ML-Agents Training Script for WSL with Conda
# This script activates the conda environment and starts training

# Navigate to project directory
cd "/mnt/c/Users/Brandon/AI Agents"

# Initialize conda for bash
eval "$(~/miniconda3/bin/conda shell.bash hook)"

# Activate conda environment
conda activate mlagents

# Run mlagents-learn with the config file
mlagents-learn Assets/Config/CoopPuzzle.yaml --run-id=coop_v1

# Deactivate when done
conda deactivate
