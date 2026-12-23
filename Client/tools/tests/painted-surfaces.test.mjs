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
 assert.doesNotMatch(shader,/ForwardAdd|GrabPass|GammaToLinearSpace/);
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
