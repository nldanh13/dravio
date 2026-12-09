// Disposable test account only. No public registration/provisioning API.
import { randomUUID,randomBytes } from 'node:crypto';
import assert from 'node:assert/strict';
import { authCall,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { openingWallet } from '../lib/opening-wallet.mjs';
import { literal } from './local-http-fixture.mjs';
export async function provisionLocalTutorial(db){
 const credentials={email:'tutorial-'+randomUUID()+'@example.invalid',password:randomBytes(24).toString('base64url')+'Aa1!'};
 const signup=await authCall(db.auth,'/signup',{body:credentials});
 assert.ok(signup.access_token);
 const identity=await verifyLocalAccessToken(db.auth,signup.access_token);
 const uid=literal(identity.uid);
 const layout=['BLD_001','BLD_002','BLD_003'].map((def_id,i)=>({building_id:'tutorial-'+i,def_id,level:1,x:-6+6*i,y:0,rotation:0,buffer_amount:0,buffer_resource:null}));
 const opening=openingWallet(),approvedName='Moc Long';
 await db.sql("begin;insert into game.accounts(uid) values("+uid+");select game.initialize_wallet("+uid+","+literal(randomUUID())+",1,"+literal(JSON.stringify(opening))+"::jsonb);select game.enroll_local_tutorial("+uid+",1,now()+interval '2 hours',"+literal(JSON.stringify(layout))+"::jsonb);insert into game.local_approved_names(uid,name,valid_until) values("+uid+","+literal(approvedName)+",now()+interval '2 hours');commit;");
 return {credentials,signup,identity,opening,approvedName};
}
