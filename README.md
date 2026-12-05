Island Demo - Unity 6.6
=======================


An updated version of the classic Unity Island Demo, the tropical island tech demo originally released with Unity 2.6.

![Screenshot](islanddemo.jpg)


Project code notes:
-------------------

- Unity version: 6.6 (6000.6.8f1). Previously upgraded to Unity 2022 LTS.
- Render pipeline: Built-in Render Pipeline, with Post Processing Stack v2.
- All the original UnityScript code has been converted to C#.
- All particles have been updated to the Shuriken particle system.
- Water and post-processing effects have been updated to work in current Unity versions.

Some key scripts that have been preserved are:

- **PerformanceTweak**: adjusts the rendering quality of the terrain and the water (Simple, Reflective, Refractive) at runtime to keep a decent frame rate.
- **UnderwaterEffects**: creates the underwater environment (fog, audio, bloom and depth of field) when the player goes below the water surface.
- **WaterLightmapFog**: editor utility (context menu "Apply Fog") that bakes underwater fog into the terrain lightmap texture.


You can see the Unity 2022 LTS version running here:

https://www.youtube.com/watch?v=ubBeW9tYXuk

Play it in the browser:

http://www.jocyf.com/Preview/IslandDemoWebGL/index.html


License
-------
The Unity project and source code license is included in the project. Read the file: "Assets License.rtf"
