# Advanced AI Mini Golf

This project is a Unity mini golf prototype that uses AI in two different ways:

1. A reinforcement learning agent trained with Unity ML-Agents.
2. An AI shot coach that gives feedback to the player using the OpenAI API.

The goal of the project was to test whether a Unity mini golf game could have an AI player that learns to play the course, and whether an LLM could give useful feedback on human player shots.

## Project Overview

The game contains a simple mini golf course where a ball can be aimed, charged, and shot toward a goal. The project supports both human play and AI training.

The ML-Agent learns to choose:

- Shot direction
- Shot power

The OpenAI shot coach analyzes the player's shot and gives feedback based on:

- Distance before and after the shot
- Shot power
- Aim error
- Obstacle hits
- Whether the shot reached the goal

## Technologies Used

- Unity
- C#
- Unity ML-Agents
- Reinforcement Learning
- OpenAI API
- TextMeshPro
- DOTween

## Important Scripts

### `PlayerMovement.cs`

Handles:

- Player aiming
- Charging shot power
- Shooting the ball
- Detecting when the ball is stationary
- Resetting the ball
- Allowing ML-Agents to shoot using code

### `GolfBallState.cs`

Stores useful gameplay data:

- Shot count
- Start position
- Last shot direction
- Last shot power
- Distance to goal
- Direction to goal
- Whether the goal was reached

### `GolfAgent.cs`

The Unity ML-Agent script. It collects observations, receives actions, gives rewards, and ends episodes.

The agent uses two continuous actions:

- Direction/yaw
- Shot power

### `GolfGoalTrigger.cs`

Detects when the ball reaches the goal.

### `ShotAnalyzer.cs`

Analyzes each player shot after the ball stops or reaches the goal.

### `OpenAIShotFeedbackService.cs`

Sends shot analysis data to the OpenAI API and receives coaching feedback.

### `ShotFeedbackUI.cs`

Displays the AI coach feedback on screen.

### `TrainingStatsUI.cs`

Displays training statistics such as number of runs and goal success rate.

## ML-Agent Observations

The agent observes:

- Direction to the goal
- Distance to the goal
- Ball velocity
- Last shot direction
- Last shot power
- Shot count
- Whether the ball is stationary

The observations are normalized where needed. For example, distance and velocity are clamped to smaller ranges before being sent to the model.

The distance to the goal is calculated only on the X/Z plane, because the mini golf gameplay happens horizontally.

## Reward System

The agent receives rewards and penalties based on its performance.

Rewards:

- Positive reward for reaching the goal
- Positive reward for reducing distance to the goal

Penalties:

- Penalty for each shot
- Penalty for hitting obstacles
- Penalty for not improving distance
- Penalty for timeout
- Penalty for reaching the maximum number of shots

The final trained model reached around 99% success rate on the test course.

## Setup Instructions

I'll do this later