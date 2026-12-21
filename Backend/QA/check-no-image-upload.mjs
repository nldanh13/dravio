// Static guard for UGC_PRESET_IDENTITY_V1: no photo picker, camera, gallery
// permission or upload middleware. Avatars, frames and alliance emblems are
// preset IDs only. Does not certify arbitrary binaries or final builds.
import { readFileSync,readdirSync,existsSync } from 'node:fs';
import { join,relative,resolve } from 'node:path';
import { fileURLToPath,pathToFileURL } from 'node:url';
const pkgNames=/(?:nativegallery|nativecamera|imagepicker|image-picker|filebrowser|nativefilepicker|simplefilebrowser|multer|busboy|formidable|express-fileupload|multiparty|connect-multiparty)/i;
const clientSource=/(?:NativeGallery|NativeCamera|ImagePicker|WebCamTexture|UserAuthorization\.WebCam|PickVisualMedia|ACTION_GET_CONTENT|ACTION_PICK|ACTION_IMAGE_CAPTURE|UIImagePickerController|PHPickerViewController|NSPhotoLibraryUsageDescription|NSPhotoLibraryAddUsageDescription|NSCameraUsageDescription|android\.permission\.CAMERA|android\.permission\.READ_MEDIA_IMAGES|android\.permission\.READ_MEDIA_VISUAL_USER_SELECTED|android\.permission\.READ_EXTERNAL_STORAGE|UnityWebRequest\.Post\s*\([^)]*(?:MultipartFormFileSection|AddBinaryData)|MultipartFormFileSection|AddBinaryData\s*\()/;
const serverSource=/(?:multipart\/form-data|from\s+['"](?:multer|busboy|formidable|express-fileupload)['"]|express\.raw\s*\(|bodyParser\.raw\s*\(|data:image\/)/i;

function walk(root,dir,visit){
  if(!existsSync(dir))return;
  for(const f of readdirSync(dir,{withFileTypes:true})){
    if(f.name==='node_modules'||f.name==='runtime'||f.name==='Library'||f.name==='test')continue;
    const path=join(dir,f.name);
    if(f.isSymbolicLink())throw Error('Unexpected symlink: '+relative(root,path));
    if(f.isDirectory()){visit(path,true);walk(root,path,visit);continue;}
    if(f.isFile()&&!f.name.endsWith('.meta'))visit(path,false);
  }
}

export function checkNoImageUpload({client,backend}){
  const errors=[];
  for(const file of ['Packages/manifest.json','Packages/packages-lock.json']){
    const path=join(client,file);
    if(!existsSync(path))continue;
    for(const pkg of Object.keys(JSON.parse(readFileSync(path,'utf8')).dependencies??{}))
      if(pkgNames.test(pkg))errors.push('Client/'+file+': '+pkg);
  }
  walk(client,join(client,'Assets'),(path,dir)=>{
    const name=relative(client,path);
    if(pkgNames.test(path.split(/[\\/]/).pop()))errors.push('Client/'+name);
    if(!dir&&/(?:\.cs|\.mm|\.m|\.java|\.kt|AndroidManifest\.xml|\.gradle|\.gradle\.kts|\.plist|\.xml)$/i.test(path)&&clientSource.test(readFileSync(path,'utf8')))
      errors.push('Client/'+name+': image picker/camera/upload marker');
  });
  walk(backend,backend,(path,dir)=>{
    if(dir)return;
    const name=relative(backend,path);
    if(path.endsWith('package.json')){
      const doc=JSON.parse(readFileSync(path,'utf8'));
      for(const pkg of Object.keys({...doc.dependencies,...doc.devDependencies}))
        if(pkgNames.test(pkg))errors.push('Backend/'+name+': '+pkg);
    } else if(/\.(?:mjs|js|cjs|ts)$/.test(path)&&!/check-no-image-upload/.test(path)&&serverSource.test(readFileSync(path,'utf8')))
      errors.push('Backend/'+name+': upload/binary body marker');
  });
  return [...new Set(errors)].sort();
}

if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
  const here=fileURLToPath(new URL('.',import.meta.url));
  const errors=checkNoImageUpload({client:resolve(here,'../../Client'),backend:resolve(here,'..')});
  console.log(JSON.stringify({status:errors.length?'FAIL':'PASS',scope:'static image picker/camera/upload markers only',errors}));
  if(errors.length)process.exitCode=1;
}
