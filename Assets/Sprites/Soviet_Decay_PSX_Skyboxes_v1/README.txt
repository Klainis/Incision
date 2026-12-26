SOVIET DECAY — PSX SKYBOXES v1.0
12 low-res skies for retro / PS1-style games: Soviet suburbs, smog, Samosbor fog, horror skies.

CONTENTS (per sky, folder NN_Name/)
  NN_Name_px/nx/py/ny/pz/nz.png   cubemap, 6 faces 512x512 (order +X -X +Y -Y +Z -Z, standard OpenGL convention)
  NN_Name_equirect_2048x1024.png equirectangular panorama 2048x1024 (three.js convention: u = atan2(z, x))
  NN_Name_cross_2048x1536.png     horizontal cross layout (for engines/tools that want one image)
All images: 15-bit colour with ordered dither, no alpha. Use NEAREST / Point filtering, no mipmaps.

SKIES
  01 Overcast Grey            grey low clouds
  02 Smog Sunset              orange smog, low sun
  03 Moonlit Night            moon, stars, thin clouds
  04 Samosbor Fog             toxic green haze
  05 Blood Sky Black Sun      red sky, eclipsed sun with corona
  06 Winter Dusk              pink dusk, falling snow
  07 Thunderstorm             heavy overcast, low storm clouds  
  08 Clear Summer Day         blue sky, cumulus, sun
  09 Zone Overcast            sickly yellow-grey overcast
  10 Nuclear Winter Ash       brown haze, weak sun, falling ash
  11 Aurora Night             green aurora, dense stars
  12 Liminal Anomaly          violet dream sky, huge pale sun

USAGE
  three.js:  scene.background = new THREE.CubeTextureLoader().load([px,nx,py,ny,pz,nz]);
             set texture.magFilter = texture.minFilter = THREE.NearestFilter.
             (three.js mirrors cubemaps on X by design; for a sky this is invisible. The equirect file is exactly
             world-correct in three.js: texture.mapping = THREE.EquirectangularReflectionMapping.)
  Godot 4:   PanoramaSkyMaterial with the equirect PNG, filter off.
  Unity:     Cubemap from the cross image (Texture Shape: Cube, Mapping: Auto), Filter Mode: Point,
             or Skybox/6 Sided with the faces.
  Unreal:    import the cross or equirect as a cube texture, Filter: Nearest.

The ground below the horizon is a dark gradient — your level geometry is expected to cover it.

HOW IT WAS MADE
Fully procedural: written in Python (numpy + Pillow), no generative AI, no photos, no third-party textures.
Checked in three.js (headless Chromium): cubemap and panorama load without errors, no visible face seams.
Not checked inside Unity / Unreal / Godot.

LICENSE
Use in personal and commercial projects (games, videos, mods). Credit appreciated, not required.
Do not resell or redistribute the images as an asset pack, on their own or modified.
