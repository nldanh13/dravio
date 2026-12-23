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
  mkdirSync(join(client,'addons','nativegallery'),{recursive:true});
  mkdirSync(join(client,'android'),{recursive:true});
  mkdirSync(join(backend,'Realm'),{recursive:true});
  const write=(path,value)=>writeFileSync(join(dir,path),value);
  rmSync(join(client,'addons','nativegallery'),{recursive:true});
  write('Client/avatar.gd','var id: String = "AVT_001"');
  write('Backend/Realm/package.json','{"dependencies":{"express":"5.2.1"}}');
  write('Backend/Realm/profile.mjs','export const avatar = id => /^AVT_\\d{3}$/.test(id);');
  assert.deepEqual(checkNoImageUpload({client,backend}),[]);

  mkdirSync(join(client,'addons','nativegallery'),{recursive:true});
  write('Client/android/AndroidManifest.xml','<uses-permission android:name="android.permission.READ_MEDIA_IMAGES"/>');
  write('Client/avatar.gd','var feed: CameraTexture = CameraTexture.new()');
  write('Backend/Realm/package.json','{"dependencies":{"multer":"2.0.0"}}');
  write('Backend/Realm/profile.mjs','app.post("/avatar", express.raw({type:"image/png"}), h);');
  const issues=checkNoImageUpload({client,backend});
  assert.equal(issues.length,5,issues.join('\n'));
  assert.ok(issues.some(p=>p.includes('nativegallery')));
  assert.ok(issues.some(p=>p.includes('multer')));
});

test('client scripts and export settings may not upload files or ask for photos',t=>{
  const dir=mkdtempSync(join(tmpdir(),'dravio-ugc-qa-'));
  t.after(()=>rmSync(dir,{recursive:true,force:true}));
  const client=join(dir,'Client'),backend=join(dir,'Backend');
  mkdirSync(join(client,'.godot'),{recursive:true});mkdirSync(backend,{recursive:true});
  const write=(name,value)=>writeFileSync(join(client,name),value);
  write('net.gd','http.request(url, headers, HTTPClient.METHOD_POST, body)');
  write('.godot/cache.gd','http.request_raw(url)');
  assert.deepEqual(checkNoImageUpload({client,backend}),[]);
  write('leak.gd','http.request_raw(url, headers, HTTPClient.METHOD_POST, jpg)');
  write('export_presets.cfg','permissions/camera=true');
  write('pick.gd','DisplayServer.file_dialog_show("", "", "", false, 0, [], done)');
  assert.deepEqual(checkNoImageUpload({client,backend}),[
    'Client/export_presets.cfg: image picker/camera/gallery marker',
    'Client/leak.gd: file upload',
    'Client/pick.gd: image picker/camera/gallery marker',
  ]);
});
