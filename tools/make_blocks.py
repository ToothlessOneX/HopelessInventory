# Hopeless Inventory -- writes Data/CubeBlocks_HopelessInventory.sbc. Copyright (c) 2026 David Mulkey, Hopeless Engineering.
# v0.3: own rugged-laptop model (model/lgen.py, built to David's reference photo). One screen: material CockpitScreen_01,
# the 1.60 x 1.00 LCD in the lid (16:10). The laptop sits on the block's bottom face: mount points Bottom (default) and Back.
def block(size, model, screens, comps, bt, destroy):
    sa = "\n".join('                <ScreenArea Name="%s" DisplayName="%s" TextureResolution="%d" ScreenWidth="%d" ScreenHeight="%d" />' % s for s in screens)
    cs = "\n".join('                <Component Subtype="%s" Count="%d" />' % c for c in comps)
    mp = "\n".join('                <MountPoint Side="%s" StartX="0" StartY="0" EndX="1" EndY="1"%s />' % (s, ' Default="true"' if s == "Bottom" else "") for s in ["Bottom", "Back"])
    return f'''        <Definition xsi:type="MyObjectBuilder_UpgradeModuleDefinition">
            <Id>
                <TypeId>UpgradeModule</TypeId>
                <SubtypeId>HopelessInventoryManager_{size}</SubtypeId>
            </Id>
            <DisplayName>Inventory Manager</DisplayName>
            <Icon>Textures\\GUI\\Icons\\HopelessInventoryManager.dds</Icon>
            <Description>Hopeless Engineering inventory computer. Sorts cargo into containers tagged [Ore] [Ice] [Ingot] [Component] [Tool] [Ammo] [Bottle] [Misc], keeps stock quotas with the assemblers, feeds the refineries by priority and keeps the reactors fuelled. Shows it on its screen and on screens named [Inventory]. Settings are in Custom Data, all on by default. by David Mulkey (Hopeless Engineering)</Description>
            <CubeSize>{size}</CubeSize>
            <BlockTopology>TriangleMesh</BlockTopology>
            <Size x="1" y="1" z="1" />
            <ModelOffset x="0" y="0" z="0" />
            <Model>{model}</Model>
            <Components>
{cs}
            </Components>
            <CriticalComponent Subtype="Computer" Index="0" />
            <MountPoints>
{mp}
            </MountPoints>
            <BlockPairName>HopelessInventoryManager</BlockPairName>
            <EdgeType>Light</EdgeType>
            <BuildTimeSeconds>{bt}</BuildTimeSeconds>
            <Upgrades />
            <ScreenAreas>
{sa}
            </ScreenAreas>
            <DamageEffectName>Damage_Electrical_Damaged</DamageEffectName>
            <DamagedSound>ParticleElectrical</DamagedSound>
            <EmissiveColorPreset>Default</EmissiveColorPreset>
            <DestroyEffect>{destroy}</DestroyEffect>
            <DestroySound>WepSmallWarheadExpl</DestroySound>
            <PCU>25</PCU>
            <IsAirTight>false</IsAirTight>
        </Definition>'''
L = block("Large", "Models\\HopelessInventoryManager_Large.mwm", [("CockpitScreen_01", "Inventory Screen", 512, 16, 10)], [("SteelPlate", 10), ("Construction", 10), ("Computer", 20), ("Display", 2)], 12, "BlockDestroyedExplosion_Large")
S = block("Small", "Models\\HopelessInventoryManager_Small.mwm", [("CockpitScreen_01", "Inventory Screen", 512, 16, 10)], [("SteelPlate", 1), ("Construction", 2), ("Computer", 6), ("Display", 1)], 6, "BlockDestroyedExplosion_Small")
open("mod/HopelessInventory/Data/CubeBlocks_HopelessInventory.sbc", "w").write('<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n    <CubeBlocks>\n' + L + "\n" + S + "\n    </CubeBlocks>\n</Definitions>\n")
