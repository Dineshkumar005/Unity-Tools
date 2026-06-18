# Unity Tools

![Status](https://img.shields.io/badge/status-beta-yellow)
![Unity](https://img.shields.io/badge/unity-6.3%2B-black)
![Beta](https://img.shields.io/badge/beta-purple)
![State Machine](https://img.shields.io/badge/state--machine-framework-red)
![Input System](https://img.shields.io/badge/input--system-new-blue)
![Event System](https://img.shields.io/badge/event--channels-messaging-green)
![Save System](https://img.shields.io/badge/save--system-persistence-yellow)
![UI Tools](https://img.shields.io/badge/ui-components-cyan)
![Object Pooling](https://img.shields.io/badge/object--pooling-performance-purple)
![AI Utilities](https://img.shields.io/badge/ai-systems-orange)
![Editor Tools](https://img.shields.io/badge/editor--tools-productivity-pink)
![License](https://img.shields.io/badge/license-personal%20use-orange)

Collection of reusable runtime and editor tools for Unity projects.

> A modular toolkit focused on common gameplay systems and editor productivity.

---

## Project Status

This project is currently in **Beta**.

APIs and systems are still evolving and may change.
Some features may be incomplete or unstable.
Use in production projects at your own discretion.

---

## Highlights

- Modular utility library (`Dk_Utils`) providing common gameplay systems.
- Strong focus on **state machines, input, and decoupled architecture**.
- Editor helpers and custom inspectors to improve workflow.
- Designed for modern Unity and the new Input System.

---

## Systems Included

The main toolkit lives in: `Assets/ThirdParty/Dk_Utils/`

Included systems:

### Runtime

- **State Machine Framework**  
  Runtime state machines with transitions, blackboards and editor support.

- **Event Channels / Messaging**  
  Decoupled event system for game-wide communication.

- **Input System Helpers**  
  Wrappers and utilities around Unity’s new Input System.

- **Save System**  
  Basic persistence utilities and examples.

- **Quest / Task / Stats Systems**  
  Gameplay progression systems with controllers and modifiers.

- **Object Pooling**  
  Reusable pooling utilities for performance.

- **AI Utilities**  
  Sensors and behaviour utilities for AI agents.

- **Scene Management**  
  Scene loading and management helpers.

- **UI Components**  
  Dialogs, progress bars, page managers and UI utilities.

---

## Unity Version

Developed using Unity **6000.3.5f1**.  
Other recent Unity versions should work but are not officially tested.

---

## How to Use

### Option 1 – Import Unity Package (recommended)

A prebuilt Unity package is available: [Dk_Utils_v0.1.0.unitypackage](Releases/Dk_Utils_v0.1.0.unitypackage)

In Unity:

1. Go to **Assets** → **Import Package** → **Custom Package...**
2. Navigate to and select the `.unitypackage` file
3. Click **Import**

---

### Option 2 – Manual Copy

Copy the `Assets/ThirdParty/Dk_Utils/` folder into your project's Assets directory.

---

## License

See [LICENSE.md](LICENSE.md)

This project is **free for personal and educational use only**.  
Commercial use, redistribution, or resale is not permitted without permission.
