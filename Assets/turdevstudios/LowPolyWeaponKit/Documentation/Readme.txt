LOW POLY WEAPON KIT  v1.0.0  -  turdevstudios
=============================================

First-person weapons, modular attachments and a ready-to-use gunsmith for Unity 2022.3+.
Full documentation: Documentation/LowPolyWeaponKit_Documentation.pdf


QUICK START
-----------
1. Import the package. If asked, click "Import TMP Essentials" (TextMeshPro).
2. Open Demo/Gunsmith.unity or Demo/FPS_Range.unity and press Play.

Built-in Render Pipeline: works out of the box.
URP: accept the "Convert" dialog after import, or run
     Tools > turdevstudios > Low Poly Weapon Kit > Convert Materials To Active Render Pipeline

New Input System only? Set Project Settings > Player > Active Input Handling to "Both".
Player builds: add both demo scenes to File > Build Settings to switch between them.


CONTROLS (FPS_Range)
--------------------
WASD move, Shift sprint, Space jump, Q/E lean
LMB fire, RMB aim, R reload, F inspect
1/2/3 or mouse wheel: rifle / pistol / dual pistols
TAB field modification menu (X clear slot, Enter save), G gunsmith


CONTENTS
--------
Weapons/      Rifle, Pistol, Dual Pistols (gunsmith + first-person models, animators)
Attachments/  29 attachment models in 7 slots
Prefabs/      Ready prefabs for all weapons and attachments
Data/         WeaponLibrary, WPN_* weapon and ATT_* attachment definitions
Audio/        Fire, suppressed fire, reload, attachment and UI sounds
UI/Icons/     Weapon and attachment icons
Demo/         Gunsmith and FPS_Range scenes
Scripts/      Runtime + Editor source (namespace turdevstudios.LowPolyWeaponKit)


SCRIPTING IN SHORT
------------------
var c = weapon.GetComponent<WeaponCustomizer>();
c.Equip(attachmentDefinition);           // mount
c.Unequip(WeaponSlot.Muzzle);            // remove
c.SaveLoadout();                         // PlayerPrefs; or c.GetLoadout().ToJson()

weaponManager.Hit += hit => { /* apply damage: weaponManager.CurrentStats.damage */ };


LICENSE
-------
All models, animations, icons, sounds and code are original work by turdevstudios,
distributed under the Unity Asset Store EULA.
Support: see the turdevstudios publisher page on the Unity Asset Store.
