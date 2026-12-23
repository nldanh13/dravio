// Structural budget and shader inclusion guards; not a GPU benchmark.
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL('../../'+p,import.meta.url),'utf8');
const world=p=>read('Assets/_Project/UI/World/'+p);

test('Painted solids keep the palette cache and two existing render purposes',()=>{
 const material=world('WorldKit.cs'), shader=world('DravioPaintedSolid.shader');
 assert.match(material,/Dictionary<Color, Material> Solid/);
 assert.match(material,/Solid\.TryGetValue\(c, out var m\)/);
 assert.match(material,/m\.enableInstancing = m\.shader\.name == "Dravio\/PaintedSolid" && SystemInfo\.supportsInstancing/);
 assert.match(material,/Shader\.Find\("Dravio\/PaintedSolid"\)/);
 assert.equal((shader.match(/^\s*Pass\s*$/gm)||[]).length,2);
 assert.equal((shader.match(/#pragma multi_compile_instancing/g)||[]).length,2);
 assert.match(shader,/UNITY_DEFINE_INSTANCED_PROP\(float4, _Color\)/);
 assert.match(shader,/SHADOW_ATTENUATION/);
 assert.match(shader,/UNITY_APPLY_FOG/);
 assert.doesNotMatch(shader,/ForwardAdd|GrabPass/);
 assert.match(shader,/#ifndef UNITY_COLORSPACE_GAMMA\s+vertexPalette = GammaToLinearSpace\(vertexPalette\);/);
 assert.equal((shader.match(/GammaToLinearSpace\(/g)||[]).length,1);
 const graphics=read('ProjectSettings/GraphicsSettings.asset');
 for(const file of ['DravioPaintedSolid.shader','IslandBattle.shader']){
  const guid=world(file+'.meta').match(/^guid: ([a-f0-9]{32})$/m)?.[1];
  assert.ok(guid);
  assert.match(graphics,new RegExp('guid: '+guid+', type: 3'));
 }
 assert.match(graphics,/m_InstancingStripping: 2/);
 assert.match(graphics,/m_CustomRenderPipeline: \{fileID: 0\}/);
});

test('Arena uses one background draw unit, continuous floor vertex colors and preserved unlit cues',()=>{
 const art=world('IslandBattleArt.cs'), arena=world('IslandBattleArena.cs'), shader=world('IslandBattle.shader');
 assert.equal((art.match(/Part\(_stage, "Battleground"/g)||[]).length,1);
 assert.match(art,/m\.Quad\("ground"/);
 assert.match(art,/mesh\.colors32 = colors/);
 assert.match(art,/BattleGroundBlend\.Edge/);
 assert.doesNotMatch(art,/m\.Tri\(outside|i < 155/);
 assert.match(art,/i = -10; i <= 10/);
 assert.match(art,/i < 36/);
 assert.match(arena,/OrganicIslandMesh\.Attach\(node\.gameObject, mesh, _material\)/);
 assert.equal((shader.match(/^\s*Pass\s*$/gm)||[]).length,1);
 assert.match(shader,/GammaToLinearSpace\(albedo\)/);
 assert.match(shader,/lerp\(half3\(1,1,1\), light, v\.color\.a\)/);
 const attach=world('OrganicIslandMesh.cs');
 assert.match(attach,/case "Battle_Torso": case "Battle_Head": case "Battle_Jaw":/);
 assert.doesNotMatch(attach,/case "Battle_Impact"|case "Battle_Marker"|case "Battle_Bolt"/);
});

test('Island palette batching and main listener ownership are explicit',()=>{
 const mesh=world('MeshKit.cs'), batch=world('IslandBuildingBatch.cs'), island=world('IslandWorld.cs');
 assert.match(mesh,/mesh\.subMeshCount = 1/);
 assert.match(mesh,/r\.sharedMaterial = IslandPalette/);
 assert.match(mesh,/PaletteOwners\.TryGetValue/);
 assert.match(batch,/_mesh\.CombineMeshes\(_pending\.ToArray\(\), true, true, false\)/);
 assert.match(batch,/const int Side = 1/);
 assert.match(mesh,/ShadowCastingMode.ShadowsOnly/);
 assert.match(island,/MeshKit.BatchShadow/);
 assert.match(batch,/if \(same\) return/);
 assert.match(island,/StaticBatchModel => _pop <= 0/);
 assert.match(island,/MainAudioListener\.GetOrCreate\(out _ownsCamera\)/);
 const listener=world('MainAudioListener.cs');
 assert.match(listener,/other\.enabled = false/);
 assert.match(listener,/cam\.gameObject\.AddComponent<AudioListener>\(\)/);
 assert.doesNotMatch(world('IslandBattleAudio.cs'),/AddComponent<AudioListener>/);
 assert.doesNotMatch(read('Assets/_Project/UI/Navigation/AudioDirector.cs'),/AddComponent<AudioListener>/);
 const gate=read('Assets/_Project/Tests/PlayMode/Playtester/PerfGate.cs');
 assert.match(gate,/IslandZoomDrawTarget = 120/);
 assert.match(gate,/islandZoom && row\.DrawMax >= IslandZoomDrawTarget/);
 assert.match(world('GroundDetails.cs'),/OrganicIslandMesh\.ColoredMesh\(p,/);
 assert.match(world('OrganicIslandMesh.cs'),/ColoredMesh\(NatureShapes\.Build\(items\)/);
});
