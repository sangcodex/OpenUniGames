# Shipping a campus and editing its cast

The player opens the lightweight Cover scene. Xiasha owns the existing letter, campus adventure and exploration controllers. Editor previews and mobile builds keep the full scene list. A desktop build separates all entries with `download` enabled. No campus service token or login is needed.

## Build and delivery

Run these commands from `unity/`. Set `Unity` to the Unity 6000.7.1f1 executable matching ProjectVersion.txt. Keep authored scenes saved. The editor's Foldbook menu also provides the desktop and recovery commands.

```sh
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheck$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Evening/OrigamiCampus.app"
```

Use an unused alphanumeric test profile for every run. On Windows select the Windows x64 target and run `Bind.PrintWindows` with an .exe destination. Rebuild bundles per platform. Distribute the app with its sibling CampusPacks directory for offline installation, or publish the matching .campus files to a static HTTPS directory. Set the release directory through `deliveryUrl` in ServiceCatalogZh.json before building or set `CAMPUS_PACK_URL` in the player process. Keep the full filenames from StreamingAssets/CampusDelivery.json. A server needs only static GET support. Use the matching version of the player and its trusted digest index. Unlisted builds require a client update. Never replace a file under the same digest name.

Downloading starts only when the player requests a campus. The client checks file length and SHA-256, verifies the scene path and mounts one selected bundle. An interrupted transfer uses a separate partial file. Uninstall from another campus or the cover with the two-step Remove button. The installation cache is under Services/CampusPacks. Maps/Explore, Maps/Duo, Maps/Story and the small local captions are independent. Restore the original matching pack or repair the configured source if the file is missing. Never distribute a player's local profile.

## A new university pull request

1. Start from dev. Assign stable unique lower-case schoolId and id values. Add a row to Assets/Community/Resources/ServiceCatalogZh.json. Increment revision and assign that value to since. Supply scene, modes, repository, branch, path, region, description, highlights and download. Use Explore for visiting campuses. Keep the first Xiasha row and the existing scene order. The shipped catalog supplies the scene whitelist and editor build order. No new C# scene constant is required for an ordinary visit.
2. Add the corresponding caption JSON under Assets/Community/Resources/Services and the plan under Assets/Campuses/Resources. Match service, branch, scene, edition, site IDs and collectible notes. The three region labels, walkable entry, ground, water outlines, door positions, signs, and stamp plate order must agree with the plan. Maps and seals are in Assets/Campuses/Prints. Assign the two textures to CampusVisit. A legacy contribution with images under Resources must move the PNG and its .meta together. Keep the plan under Resources.
3. Retain editable Models/*.blend and Exports/*.folio for the Halls and Gardens documents. Import both with Press.Import, then run CampusPrint.OpenNewSheets for missing scenes only. Set art to the name of a representative Halls mesh if the campus should have a custom thumbnail. Run CampusPortraits.Trips. An optional entry in Assets/Community/Resources/SupperZh.json adds an invitation, a valid destination ID, two dishes and their letters. Schools without that data omit the supper action.
4. Check both an upgraded profile and a new player. Run the commands above. Test doors, map, stamps, terrain, provisions, installation, removal and position recovery. Open the PR against dev. Avoid unrelated edits to shared scenes and existing save identifiers.

## Paper characters

See [Readers.md](Readers.md) for the six club members, their moving parts, reader card portraits and save IDs.

For skinned GLB characters, see [ActorQA.md](ActorQA.md) for desktop and WebGL budgets, headless validation, turntables and pose comparisons.

Open Models/Student.blend, Models/PaperCats.blend and Models/EveningCats.blend in Blender. The student has 25 named pivots and 23 meshes. Preserve local pivots, names, face colours in the Pigment attribute, Card stock and the Fibre UV map. Animation owns the student joint transforms in Unity. Edit meshes in Edit Mode. Topology and rig conventions for a new skinned character will need separate animation retargeting. Units are metres, with Unity (x,y,z) mapped to Blender (x,z,y). Keep the ground root at the origin. The original patterns can be inspected with StudentWorkshop.Export in Build/Student.json. Atelier/student.py refuses to overwrite an existing master.

```sh
blender -b Atelier/Models/Student.blend --python-exit-code 1 -P Atelier/press.py
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Press.Import -cuts Student -meshesOnly -replaceCuts
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusPortraits.Trips
```

StudentWorkshop.Check checks parity with the original procedural pattern, including triangle counts and bounds. An intentional sculpt will change that baseline. Use the same export and import process with EveningCats, then run CampusPortraits.Cats. The optional `Tools/Install-Papercraft.command` installs [xikhar/papercraft](https://github.com/xikhar/papercraft/tree/d47993ebd53cb26e9ea9ad8af4a145ef8bfe033b) with its MIT license under .agents/skills. It preserves an existing installation. Set PAPERCRAFT_SOURCE to a local upstream checkout for offline installation. The Unity build uses its own meshes and shaders.

## Playthrough verification

Bind.Profile builds the local Measure.app with the CAMPUS_PLAYTEST scripting define. The release player excludes the automation. Examples below require a visible desktop with Metal, focus for the keyboard run and an unused OCCheck profile. Logs contain a PROOF complete line on success. The controls exercise the actual scene flow. Longer walks and joint inputs are accelerated by the harness. The network pair uses the regular Postbox protocol at game speed.

```sh
for scenario in campus journey duo cover readers; do
  Build/Measure.app/Contents/MacOS/OrigamiCampus -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -foldprofile "OCCheck$scenario$(date +%s)" -eveningProof "$scenario" "$PWD/Build/Checks/$scenario" -logFile "$PWD/Build/$scenario.log"
done
```

For the network playthrough launch two instances with scenarios host and guest, using a fresh shared evidence directory and different new profiles. The delivery scenario also checks cancellation and cache repair. An HTTP loopback server is permitted only in the playtest build. Normal remote sources require HTTPS.
