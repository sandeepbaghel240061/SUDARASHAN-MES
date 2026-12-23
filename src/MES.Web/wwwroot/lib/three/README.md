three.js r170 (MIT, see LICENSE), copied unchanged from the npm package `three@0.170.0`, except that the import of
`'three'` in the three add-on files is rewritten to `./three.module.min.js` so that no import map is needed:

- build/three.module.min.js
- examples/jsm/loaders/GLTFLoader.js
- examples/jsm/controls/OrbitControls.js
- examples/jsm/utils/BufferGeometryUtils.js

To update: `npm pack three@<version>`, copy the four files again and repeat the import rewrite.
