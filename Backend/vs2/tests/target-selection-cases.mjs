export function runTargetCases(assert,r,api){
 let n=0;const eq=(a,b,label)=>{assert.equal(a,b,label);n++;};
 const field={width_milli:12000,height_milli:8000};
 const e=(entity_id,side,position,x_milli,y_milli,hp_milli,max_hp_milli,atk_milli,target_id=null)=>({entity_id,side,position,x_milli,y_milli,hp_milli,max_hp_milli,atk_milli,target_id});
 const p=e('p','player',0,1000,1000,90,100,20),a=e('a','player',1,1000,3000,20,100,30),b=e('b','player',2,1000,5000,90,1000,10);
 const x=e('x','enemy',0,3000,1000,100,1000,10,'a'),y=e('y','enemy',1,3000,2000,50,100,40,'b'),z=e('z','enemy',2,8000,1000,1,100,20,'p');
 const rows=[p,a,b,x,y,z];
 const opp=(priority,range=null,list=rows)=>api.chooseOpponent(r,field,list,'p',priority,range).entity_id;
 const ally=(mode,range=10000,list=rows)=>api.chooseAlly(r,field,list,'p',mode,range).entity_id;
 eq(api.chebyshevMilli(p,y),2000,'Chebyshev');eq(opp('nearest'),'x','distance tie');
 eq(opp('lowest_hp'),'z','fraction');eq(opp('strongest'),'y','ATK');eq(opp('protect_ally'),'y','protect');
 eq(opp('nearest',1999),null,'outside');eq(opp('nearest',2000),'x','inclusive');
 eq(opp('lowest_hp',2000),'x','in range');eq(opp('protect_ally',2000),'y','threat');
 eq(opp('protect_ally',2000,[p,a,b,x,{...y,target_id:'p'},z]),'x','fallback');
 eq(opp('nearest',null,[p,a,b,{...x,hp_milli:0},y,z]),'y','dead');
 eq(opp('nearest',null,[{...p,hp_milli:0},a,b,x,y,z]),null,'dead actor');
 eq(ally('lowest_hp_ally'),'b','ally ratio');eq(ally('highest_missing_hp_ally'),'b','missing HP');
 eq(ally('lowest_hp_ally',0),'p','self included');eq(ally('self',0),'p','self');
 eq(api.chooseCatalogEnemy(r,field,[p,a,b,{...x,enemy_id:'ENM_002'},y,z],'x','ENM_002').entity_id,'b','enemy priority');
 eq(Object.isFrozen(api.chooseOpponent(r,field,rows,'p','nearest')),true,'immutable');
 const big=Number.MAX_SAFE_INTEGER;
 const huge=[p,a,b,{...x,hp_milli:big-2,max_hp_milli:big-1},{...y,hp_milli:big-1,max_hp_milli:big},z];
 eq(opp('lowest_hp',2000,huge),'x','exact BigInt ratio');
 for(const bad of [[...rows,{...x}], [p,a,b,{...x,position:1},y,z],
  [p,a,b,{...x,hp_milli:1001},y,z],[p,a,b,{...x,x_milli:12000},y,z],
  [p,a,b,{...x,target_id:'missing'},y,z],[p,a,b,{...x,target_id:'y'},y,z]]){
  assert.throws(()=>opp('nearest',null,bad),TypeError);n++;
 }
 assert.throws(()=>opp('nearest',-1),TypeError);n++;assert.throws(()=>opp('unknown'),TypeError);n++;
 assert.throws(()=>api.chooseCatalogEnemy(r,field,rows,'x','ENM_002'),TypeError);n++;
 let seed=0x1234abce;
 for(let i=0;i<1000;i++){
  const list=[...rows];
  for(let j=list.length-1;j>0;j--){seed=(Math.imul(seed,1664525)+1013904223)>>>0;const k=seed%(j+1);[list[j],list[k]]=[list[k],list[j]];}
  for(const mode of ['nearest','lowest_hp','strongest','protect_ally'])assert.equal(opp(mode,null,list),opp(mode));
  assert.equal(ally('lowest_hp_ally',10000,list),'b');
 }
 return {assertions:n,permutation_cases:1000,permutation_assertions:5000};
}
