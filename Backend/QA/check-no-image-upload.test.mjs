import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtempSync,mkdirSync,writeFileSync,rmSync} from 'node:fs';
import {join} from 'node:path';
import {tmpdir} from 'node:os';
import {checkNoImageUpload} from './check-no-image-upload.mjs';

test('preset-only identity: flags picker plugins, camera/gallery permissions and upload middleware',t=>{
  const dir=mkdtempSync(join(tmpdir(),'dravio-ugc-qa-'));
  t.after(()=>rmSync(dir,{recursive:true,force:true}));
  const client=join(dir,'Client'),backend=join(dir,'Backend');
  mkdirSync(join(client,'Packages'),{recursive:true});
  mkdirSync(join(client,'Assets','Plugins','Android'),{recursive:true});
  mkdirSync(join(backend,'Realm'),{recursive:true});
  const write=(path,value)=>writeFileSync(join(dir,path),value);
  write('Client/Packages/manifest.json','{"dependencies":{"com.unity.ugui":"2.0.0"}}');
  write('Client/Assets/Avatar.cs','class Avatar { string id = "AVT_001"; }');
  write('Backend/Realm/package.json','{"dependencies":{"express":"5.2.1"}}');
  write('Backend/Realm/profile.mjs','export const avatar = id => /^AVT_\\d{3}$/.test(id);');
  assert.deepEqual(checkNoImageUpload({client,backend}),[]);

  write('Client/Packages/manifest.json','{"dependencies":{"com.yasirkula.nativegallery":"1.0.0"}}');
  write('Client/Assets/Plugins/Android/AndroidManifest.xml','<uses-permission android:name="android.permission.READ_MEDIA_IMAGES"/>');
  write('Client/Assets/Avatar.cs','var cam = new WebCamTexture();');
  write('Backend/Realm/package.json','{"dependencies":{"multer":"2.0.0"}}');
  write('Backend/Realm/profile.mjs','app.post("/avatar", express.raw({type:"image/png"}), h);');
  const issues=checkNoImageUpload({client,backend});
  assert.equal(issues.length,5,issues.join('\n'));
  assert.ok(issues.some(p=>p.includes('nativegallery')));
  assert.ok(issues.some(p=>p.includes('multer')));
});
