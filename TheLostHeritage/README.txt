THE LOST HERITAGE - UNITY STARTER (version 2, Team Silver Arrow)

The whole game builds itself in code: menu, intro, 3 levels with timers, results, help, journal,
pause and save, the Secret Exit, outro, reward screen and credits. You do not need to drag objects
into the scene or wire anything in the Inspector.

SET UP (Member 3 does this once, then shares the project on GitHub)
1. Unity Hub > Installs: install the same Unity version for all 5 members
   (Unity 6 LTS recommended, or 2022.3 LTS) with "Android Build Support",
   including "OpenJDK" and "Android SDK & NDK Tools".
2. Unity Hub > New project > template "2D (Built-In Render Pipeline)" (or "2D" in 2022.3).
   Name: TheLostHeritage. Save it in a folder path without spaces.
3. Close Unity. Copy this zip's "Assets/_Project" folder into the project's "Assets" folder.
   Copy ".gitignore" into the project's main folder (next to the Assets folder).
4. Open the project again and wait for the import to finish.
5. Open Assets/Scenes/SampleScene and press Play. The menu appears by itself.
   Laptop keys: A/D or arrows to walk, E or Space to interact, Esc for pause.

ANDROID APK
- Unity 6: File > Build Profiles > Android > Switch Platform.  Unity 2022.3: File > Build Settings > Android > Switch Platform.
- Make sure Scenes/SampleScene is in the scene list.
- Player Settings: Company Name "Silver Arrow", Product Name "The Lost Heritage",
  Default Icon = Assets/_Project/Art/Icons/icon.png,
  Resolution and Presentation > Default Orientation = Landscape Left,
  Other Settings > Package Name = com.silverarrow.lostheritage.
- Leave "Build App Bundle (Google Play)" off, then Build. You get an .apk.

ADDING ART AND AUDIO
Put files in Assets/_Project/Resources with exactly the names in Resources/FILE_NAMES.txt.
Anything missing is drawn as a simple stand-in, so the game always runs.

CHANGING TEXT
All story text, level settings, timers, hints, facts, Terabai answers and credits are in
Assets/_Project/Scripts/Core/Content.cs.

NOTE
These scripts were written for Unity 6 and 2022.3 and checked for syntax and consistency,
but not yet run inside Unity. Press Play after importing and read the Console:
Unity names the file and line of any problem.
