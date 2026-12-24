"""Copy the licensed subset locally. Never write into the pack library."""
from pathlib import Path
import re
import shutil
import sys

source = Path(sys.argv[1] if len(sys.argv) > 1 else "../synty-assets-library/Assets/Synty").resolve()
dest = Path("Assets/Cyber/Resources/LocalArt").resolve()
dest.mkdir(exist_ok=True)
packs = ["PolygonCyberCity", "PolygonBossZombies", "PolygonConstruction", "PolygonSciFiHorror"]
index = {}
for pack in packs:
    for meta in (source / pack).rglob("*.meta"):
        with meta.open(errors="replace") as stream:
            stream.readline()
            index[stream.readline().strip().split()[-1]] = meta.with_suffix("")

seen = set()
def copy(path, folder=""):
    if path in seen:
        return
    seen.add(path)
    target = dest / folder / path.name
    target.parent.mkdir(exist_ok=True)
    if path.suffix == ".prefab" and path.parent.name != "Characters" and "ZombieBoss" not in path.name:
        target = dest / "Modules" / path.name
        target.parent.mkdir(exist_ok=True)
    info = Path(str(path) + ".meta").read_text()
    if path.suffix in (".png", ".tga"):
        limit = 128 if folder == "HUD" else 1024
        info = re.sub(r"maxTextureSize: \d+", f"maxTextureSize: {limit}", info)
    if path.suffix == ".mat":
        # Keep character prefab material IDs and only sample the two supported maps.
        text = path.read_text()
        text = text[:text.index("---")] + "--- !u!21 " + text.split("--- !u!21 ")[1].split("---")[0]
        text = re.sub(r"m_Shader: .*", "m_Shader: {fileID: 4800000, guid: 61b71e313f0541ce805b4922426fb3d8, type: 3}", text)
        text = re.sub(r"(- _(?!Albedo_Map|Emission_Map)\w+:\s+m_Texture:) .*", r"\1 {fileID: 0}", text)
        target.write_text(text)
    else:
        shutil.copyfile(path, target)
    Path(str(target) + ".meta").write_text(info)
    if path.suffix in (".prefab", ".mat"):
        for guid in set(re.findall(r"guid: ([0-9a-f]{32})", target.read_text())):
            if guid == "61b71e313f0541ce805b4922426fb3d8" or guid.startswith("00000000"):
                continue
            dep = index[guid]
            assert dep.suffix in (".mat", ".fbx", ".png", ".prefab", ".asset"), dep
            copy(dep)

city, boss, works, horror = [source / p for p in packs]
locomotion = source / "AnimationBaseLocomotion"
# The retargeting avatar references a shared costume from the idle sample.
copy(source / "AnimationIdles/Samples/Materials/Dummy_Mat.mat")
copy(locomotion / "Meshes/PolygonSyntyCharacter.fbx")
for variant, suffix in (("Masculine", "Masc"), ("Feminine", "Femn")):
    clips = locomotion / "Animations/Polygon" / variant
    copy(clips / f"Locomotion/Walk/A_Walk_F_RootMotion_{suffix}.fbx")
    copy(clips / f"Idle/A_Idle_Standing_{suffix}.fbx")
for name in ("Mercenary_Male", "Cyborg_Female", "Street_Male", "Female_Soldier",
             "Male_Soldier", "Racer_Female", "Robot_Damaged", "Robot_Mercenary",
             "Rich_Female", "Cyborg_Male", "Mercenary_Female", "Rich_Male"):
    copy(city / f"Prefabs/Characters/SM_Chr_{name}_01.prefab")
for name in ("Brute", "Wretch"):
    copy(boss / f"Prefabs/SM_Chr_ZombieBoss_{name}_01.prefab")
for part in ("Bld_Wall_Shop_01 Bld_Wall_Shop_03 Bld_Wall_Window_Old_01 Bld_Background_Building_02 "
             "Bld_Floor_Grating_01 Bld_Pipe_Large_Group_01 Bld_Pipe_Large_Hatch_01 "
             "Prop_Robot_Posed_Pile_01 Prop_Barricade_Military_01 Env_Junk_Pile_05 "
             "Wep_Pistol_01 Wep_Rifle_01 Wep_Shock_Stick_01 Prop_Shield_01 Chr_Attach_Backpack_01 Chr_Attach_Headset_01 "
             "Bld_Door_Double_01 Prop_Street_Light_04 Prop_Vending_Machine_01 "
             "Prop_Street_Console_01 Prop_Crate_01 Env_Junk_Pile_03 Prop_Trash_Bin_01 "
             "Prop_Hospital_Bed_01 Prop_Propane_Tank_01 Prop_Canopy_04 Prop_Greeble_Wall_02 Bld_Metal_Pipe_Frame_01").split():
    copy(city / f"Models/SM_{part}.fbx")
copy(works / "Models/SM_Prop_Ladder_01.fbx")
copy(works / "Textures/PolygonConstruction_Texture_01_A.png")
for texture in ("Building/Wall_21.png", "Building/Floor_01.png", "Misc/Mesh_01.tga"):
    copy(city / "Textures" / texture)
for part in ("Bld_Base_Floor_Combined_01 Bld_Base_Wall_01 Bld_Base_Wall_Window_Double_01 "
             "Bld_Base_Wall_Window_01 Bld_Base_Wall_Door_01 Bld_Door_Single_01 Bld_Base_Pillar_01 "
             "Bld_Wall_Shop_01 Bld_Wall_Shop_03 Bld_Wall_Shop_04 Bld_Wall_Window_Old_01 "
             "Bld_Railing_Straight_02 Bld_Railing_Straight_03 Bld_Pipe_Small_01 Bld_Train_Rail_Straight_01 "
             "Prop_Canopy_02 Prop_Greebles_19 Prop_Cardboard_Box_01 Prop_Billboard_Backing_Verticle_01 "
             "Bld_Train_Rail_Strut_01 Veh_Train_Cockpit_01 Veh_Train_Middle_01 Prop_Antenna_03 "
             "Prop_Greeble_Wall_02 Prop_Greebles_12 Prop_Greebles_16 Prop_Cardboard_Junk_02 Prop_Trash_Skip_01 "
             "Prop_Wires_01 Prop_Wires_04 Prop_Bench_Seat_01 Prop_Canopy_Pole_01 "
             "Prop_Hover_Light_07 Prop_Street_Light_05 Prop_Food_Shelf_01_Insert_01 "
             "Prop_Billboard_Backing_Small_01 Bld_Railing_Rail_Straight_01").split():
    copy(next((city / "Prefabs").rglob("SM_" + part + ".prefab")))
# Use a separate path for the retargeting rig. Its name also occurs in Base Locomotion.
motion = source / "AnimationGoblinLocomotion"
copy(source / "AnimationEmotesAndTaunts/Samples/Meshes/PolygonSyntyCharacter.fbx", "Sewer")
copy(motion / "Samples/Materials/M_Dummy.mat")
for rig in ("Sidekick", "Polygon"):
    copy(motion / f"Meshes/Mask_{rig}SyntyCharacter.mask")
for name in ("Idles/A_POLY_GBL_Idle_Standing_Neut", "Idles/A_POLY_GBL_Idle_Fidget_Swipe_Neut",
             "Locomotion/Walk/A_POLY_GBL_Walk_F_RM_Neut"):
    copy(motion / f"Animations/Polygon/Neutral/{name}.fbx")
copy(horror / "Materials/Alts/PolygonSciFiHorror_01_A.mat")
for part in ("Bld_Pillar_01 Bld_Railing_01 Bld_Wall_Reactor_01 Prop_Extractor_Fan_01 "
             "Prop_Pipe_Large_Bundle_01 Prop_Pipe_Damaged_01 Prop_Cryopod_Broken_01 "
             "Prop_Generator_01 Prop_Barrel_01 Prop_Console_02 Prop_Cable_Pile_07 "
             "Wep_Surgical_Tool_01 Prop_Sign_Medical_01 Prop_Specimen_Tank_01 "
             "Prop_Cage_01 Prop_Body_Bag_01 Prop_Specimen_Chamber_01 Prop_Alien_Specimen_01").split():
    copy(horror / f"Models/SM_{part}.fbx", "Sewer")
hud = source / "InterfaceSciFiSoldierHUD/Sprites"
for group, names in {
    "Inventory": "Armor Backpack Chemistry Currency Healing Helmet Notes Science Weapon",
    "Map": "Ammo Fire Flag Lightning Message Target",
}.items():
    for name in names.split():
        copy(hud / f"Icons_{group}/ICON_SciFiSoldier_{group}_{name}_01.png", "HUD")
for weapon in ("Pistol", "Rifle", "Shock_Stick"):
    copy(hud / f"Icons_Weapons/ICON_SM_Wep_{weapon}_01_SciFiCyberCity_Clean.png", "HUD")
# Unity already stores the nine-slice borders in the original sprite metadata.
portal = source.parent / "Honeti/ScifiBlueGUI"
for name in ("Panel1 Panel1Stroke Panel1Glow Panel2 Panel2Stroke BasicPanelGradient "
             "WindowSmallFrame WindowSmallBg WindowFrame WindowBg GlowingLineThin BottomLine").split():
    copy(portal / f"Textures/Panels/{name}.png", "Portal")
for name in ("ArrowCurvedLeft ArrowCurvedRight ArrowDown ArrowUp02 ArrowLeft02 ArrowRight02 ArrowDown02 "
             "DogTag Backpack Tiles Chat Pause Compass SignalFull Eye Camera Heart Bolt Shield HealthKit "
             "Cart Bill Chest MapMarker WarningTriangle Warning02 Crosshair Air").split():
    copy(portal / f"Textures/Icons/128/{name}.png", "Portal")
# Orbitron Bold references these fallback weights. Bundle their license with the fonts.
for name in ("Bold", "Medium", "Regular", "SemiBold", "Black"):
    copy(portal / f"Fonts/Orbitron-{name}.ttf", "Portal")
copy(portal / "Fonts/OFL.txt", "Portal")
print("Local assets:", len(seen))
