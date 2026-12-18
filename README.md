# Museum AR Navigation

An Augmented Reality (AR) application designed to help museum visitors navigate to exhibits, interact with 3D models, and explore historical information.

## 1. Key Features

- Indoor navigation to selected exhibits.
- AR navigation arrows displayed in the real-world environment.
- Automatic route updates based on the user's position after calibration.
- Interactive hotspots located at exhibit positions.
- Interactive 3D visualization with rotation and zoom controls.
- Detailed exhibit information and descriptions.

## 2. Technologies Used

| Technology | Purpose |
|---|---|
| Unity 6 and C# | Application development |
| Polycam | 3D scanning and reconstruction of environments and artifacts |
| Blender | 3D model processing and preparation |
| AI Navigation (NavMesh) | Pathfinding and route calculation |
| AR Foundation | AR functionality integration |
| Google ARCore | Motion tracking and plane detection |
| URP and OpenGL ES 3.0 | Graphics rendering |
| Render-to-Texture | 3D model visualization within the user interface |
| Input System | Touch and gesture handling |

## 3. Project Structure

- `Assets/Scenes/` contains the desktop and mobile AR scenes and their baked NavMesh assets.
- `Assets/Scripts/` contains shared navigation, map, and artifact viewer logic, along with desktop controls.
  - `AR/` contains mobile calibration, hotspot input, touch gestures, and safe-area handling.
  - `Editor/` contains Unity Editor tools for grid editing, AR setup, validation, and APK builds.
- `Assets/Maps/` contains the text grids that define walkable areas and exhibit targets.
- `Assets/Artifacts/` contains scanned exhibit models, artifact prefabs, and the viewer's render texture.
- `Assets/Models/`, `Assets/Materials/`, and `Assets/Textures/` contain environment models and shared visual assets.
- `Assets/Perfabs/` contains the reusable floor tiles and navigation arrows.
- `Assets/Settings/` and `Assets/XR/` contain rendering and XR configuration.
- `Packages/` declares Unity package dependencies, and `ProjectSettings/` stores project-wide settings.

## 4. Development Workflow

1. Scan the museum environment and artifacts using Polycam.
2. Process and prepare 3D models using Blender.
3. Create a 2D grid map stored in a TXT file.
4. Generate the NavMesh and implement navigation in the desktop application.
5. Develop interactive hotspots and the 3D artifact viewer.
6. Integrate AR Foundation and ARCore to develop the mobile AR application.
7. Build the APK and conduct testing on an Android device.

## 5. User Guide

### Desktop Application

Open the project using Unity 6000.6.9f1 and run the `Museum_Demo` scene.

- Use WASD to move around.
- Hold the right mouse button to change the viewing direction.
- Select an exhibit and start navigation.
- Follow the navigation arrows.
- Click a hotspot to view and interact with the corresponding 3D artifact.

### Mobile AR Application

Download and install `Museum_AR_Demo.apk` on an Android device that supports ARCore.

1. Open the application and grant camera permission.
2. Stand at the designated starting position, face the predefined direction, and tap **Calibrate**.
3. Select an exhibit and start navigation.
4. Follow the AR navigation arrows.
5. Tap a hotspot to view the corresponding 3D artifact and its description.
6. Drag to rotate the model and pinch to zoom in or out.
7. Close the artifact viewer to return to the navigation interface.

## 6. Experimental Results

The system was successfully implemented on both desktop and mobile AR platforms, demonstrating navigation, route guidance, and interactive 3D visualization for three museum artifacts:

- 60 mm Naval Mortar.
- Dry Well.
- Mother Statue.

Due to time constraints and practical limitations, the mobile AR application was tested in a café instead of an actual museum. Tables were used to represent exhibit locations.

The navigation map was adapted to the experimental environment while retaining the original museum artifacts, information, and application features.

## 7. Limitations and Future Development

- Automate map generation from 3D scanning data.
- Implement automatic initial localization to replace manual calibration.
- Support multiple maps and seamless navigation between exhibition areas.
- Improve positioning accuracy and conduct further testing in actual museum environments.


