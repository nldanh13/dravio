import test from 'node:test';
import assert from 'node:assert/strict';
import {checkTexture, checkAudio} from '../check-asset-imports.mjs';

const texture = ({readable = 0, mip = 1, type = 0, max = 2048, android = 50, overridden = 1} = {}) => `TextureImporter:
  mipmaps:
    enableMipMap: ${mip}
  isReadable: ${readable}
  maxTextureSize: ${max}
  textureType: ${type}
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: ${max}
    textureFormat: -1
    overridden: 0
  - serializedVersion: 4
    buildTarget: Android
    maxTextureSize: ${max}
    textureFormat: ${android}
    overridden: ${overridden}
`;

test('ảnh thế giới đúng chuẩn thì đạt', () => {
  assert.deepEqual(checkTexture('Assets/Art/World/rock.png', texture(), [1024, 1024]), []);
});

test('bắt Read/Write, thiếu ASTC Android và ảnh gốc 4K+', () => {
  const errors = checkTexture('Assets/Art/World/sky.png', texture({readable: 1, overridden: 0}), [8192, 4096]);
  assert.equal(errors.length, 3);
});

test('Read/Write chỉ được phép trong ReadWrite/', () => {
  assert.deepEqual(checkTexture('Assets/Art/ReadWrite/mask.png', texture({readable: 1}), null), []);
});

test('UI phải tắt mipmap và dùng ASTC 4x4', () => {
  const errors = checkTexture('Assets/Art/UI/panel.png', texture({mip: 1, type: 8, android: 50}), null);
  assert.equal(errors.length, 2);
  assert.deepEqual(checkTexture('Assets/Art/UI/panel.png', texture({mip: 0, type: 8, android: 48}), null), []);
});

test('rồng tối đa 1024', () => {
  assert.equal(checkTexture('Assets/Art/Dragons/fire.png', texture({max: 2048}), null).length, 2);
});

test('skin chỉ kiểm Read/Write, mipmap và cỡ ảnh gốc', () => {
  const path = 'Assets/_Project/Resources/Skins/v/icon.png';
  assert.deepEqual(checkTexture(path, texture({mip: 0, overridden: 0}), [512, 512]), []);
  assert.equal(checkTexture(path, texture({mip: 0}), [2048, 512]).length, 1);
});

test('nhạc nền Vorbis Streaming từ WAV/OGG, hiệu ứng ngắn ADPCM trong RAM', () => {
  const audio = (load, format) => `AudioImporter:\n  defaultSettings:\n    serializedVersion: 2\n    loadType: ${load}\n    compressionFormat: ${format}\n`;
  assert.deepEqual(checkAudio('Assets/Audio/Music/theme.ogg', audio(2, 1)), []);
  assert.equal(checkAudio('Assets/Audio/Music/theme.ogg', audio(0, 1)).length, 1);
  assert.equal(checkAudio('Assets/Audio/Ambience/storm.mp3', audio(2, 1)).length, 1, 'MP3 lặp có khoảng lặng');
  assert.deepEqual(checkAudio('Assets/Audio/Sfx/click.wav', audio(1, 2)), []);
  assert.equal(checkAudio('Assets/Audio/Sfx/click.wav', audio(1, 1)).length, 1, 'Vorbis cho tiếng bấm tốn CPU');
  assert.deepEqual(checkAudio('Assets/Audio/Voice/roar.ogg', audio(1, 1)), []);
  assert.equal(checkAudio('Assets/Audio/Voice/roar.ogg', audio(0, 1)).length, 1, 'giải nén toàn bộ tốn RAM');
});

test('sprite trong thế giới phải dùng lưới Tight, UI giữ FullRect', () => {
  const sprite = mesh => texture({mip: 0, type: 8}) + `  spriteMeshType: ${mesh}\n`;
  assert.deepEqual(checkTexture('Assets/Art/World/cloud.png', sprite(1), null), []);
  assert.equal(checkTexture('Assets/Art/World/cloud.png', sprite(0), null).length, 1);
  const ui = texture({mip: 0, type: 8, android: 48}) + '  spriteMeshType: 0\n';
  assert.deepEqual(checkTexture('Assets/Art/UI/panel.png', ui, null), []);
});
