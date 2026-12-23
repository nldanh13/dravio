// Static guard for UGC_PRESET_IDENTITY_V1: no photo picker, camera, gallery
// permission or upload middleware. Avatars, frames and alliance emblems are
// preset IDs only. Does not certify arbitrary binaries or final builds.
import { readFileSync,readdirSync,existsSync } from 'node:fs';
import { join,relative,resolve } from 'node:path';
import { fileURLToPath,pathToFileURL } from 'node:url';
const pkgNames=/(?:nativegallery|nativecamera|imagepicker|image-picker|filebrowser|nativefilepicker|simplefilebrowser|multer|busboy|formidable|express-fileupload|multiparty|connect-multiparty)/i;
const clientSource=/(?:CameraServer|CameraTexture|CameraFeed|\bFileDialog\b|file_dialog_show|FEATURE_NATIVE_DIALOG_FILE|NativeGallery|NativeCamera|ImagePicker|PickVisualMedia|ACTION_GET_CONTENT|ACTION_PICK|ACTION_IMAGE_CAPTURE|UIImagePickerController|PHPickerViewController|NSPhotoLibraryUsageDescription|NSPhotoLibraryAddUsageDescription|NSCameraUsageDescription|permissions\/(?:camera|read_media_images|read_external_storage)=true|android\.permission\.CAMERA|android\.permission\.READ_MEDIA_IMAGES|android\.permission\.READ_MEDIA_VISUAL_USER_SELECTED|android\.permission\.READ_EXTERNAL_STORAGE)/;
// The client only sends JSON and the binary island wire; it never uploads a file.
const clientUpload=/(?:multipart\/form-data|\brequest_raw\s*\()/;
const clientText=/(?:\.gd|\.tscn|\.tres|\.godot|\.cfg|\.gdextension|\.mm|\.m|\.java|\.kt|\.gradle|\.gradle\.kts|\.plist|\.xml)$/i;
const serverSource=/(?:multipart\/form-data|from\s+['"](?:multer|busboy|formidable|express-fileupload)['"]|express\.raw\s*\(|bodyParser\.raw\s*\(|data:image\/)/i;

function walk(root,dir,visit){
  if(!existsSync(dir))return;
  for(const f of readdirSync(dir,{withFileTypes:true})){
    if(f.name==='node_modules'||f.name==='runtime'||f.name==='.godot'||f.name==='build'||f.name==='test')continue;
    const path=join(dir,f.name);
    if(f.isSymbolicLink())throw Error('Unexpected symlink: '+relative(root,path));
    if(f.isDirectory()){visit(path,true);walk(root,path,visit);continue;}
    if(f.isFile())visit(path,false);
  }
}

export function checkNoImageUpload({client,backend}){
  const errors=[];
  walk(client,client,(path,dir)=>{
    const name=relative(client,path);
    if(pkgNames.test(path.split(/[\\/]/).pop()))errors.push('Client/'+name);
    if(!dir&&clientText.test(path)) {
      const text=readFileSync(path,'utf8');
      if(clientSource.test(text))errors.push('Client/'+name+': image picker/camera/gallery marker');
      if(clientUpload.test(text))errors.push('Client/'+name+': file upload');
    }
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
