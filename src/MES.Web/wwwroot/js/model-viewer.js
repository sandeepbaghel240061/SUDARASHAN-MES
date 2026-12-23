// 3D model viewer for the portal. Written for SUDARASHAN-MES on top of three.js (MIT, in lib/three).
// One viewer lives in one container element. Every function takes that element, so Blazor only has to keep the
// ElementReference. The scene is drawn on demand (when something changed), not 60 times a second.
import * as THREE from '../lib/three/three.module.min.js';
import { GLTFLoader } from '../lib/three/GLTFLoader.js';
import { OrbitControls } from '../lib/three/OrbitControls.js';

const viewersByElement = new WeakMap();

const HIGHLIGHT_COLOUR = 0xff8c00;
const FADED_OPACITY = 0.3;

// The glTF loader renames nodes (spaces become underscores, some characters are removed). Do the same to find them.
function sanitizeNodeName(name) {
    return name.replace(/\s/g, '_').replace(/[\[\]\.:\/]/g, '');
}

function parseVector(text) {
    if (!text) {
        return null;
    }
    const numbers = text.split(',').map(Number);
    return numbers.length === 3 && numbers.every(Number.isFinite) ? new THREE.Vector3(numbers[0], numbers[1], numbers[2]) : null;
}

export function createViewer(element) {
    disposeViewer(element);

    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: false });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.setClearColor(0xeef1f5);
    element.appendChild(renderer.domElement);
    renderer.domElement.style.display = 'block';

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(40, 1, 0.01, 1000);
    camera.position.set(3, 2.5, 3);
    scene.add(new THREE.HemisphereLight(0xffffff, 0x8a94a3, 1.1));
    const keyLight = new THREE.DirectionalLight(0xffffff, 2.2);
    keyLight.position.set(4, 8, 5);
    scene.add(keyLight);
    const fillLight = new THREE.DirectionalLight(0xffffff, 0.8);
    fillLight.position.set(-5, 3, -4);
    scene.add(fillLight);

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = false;

    const markerLayer = document.createElement('div');
    markerLayer.className = 'model-viewer-markers';
    element.appendChild(markerLayer);

    const viewer = {
        element, renderer, scene, camera, controls, markerLayer,
        model: null, parts: new Map(), center: new THREE.Vector3(), radius: 1,
        explodeFactor: 0, highlighted: null, markers: [], dotNetReference: null,
        needsRender: true, tween: null, disposed: false,
    };

    controls.addEventListener('change', () => { viewer.needsRender = true; });
    viewer.resizeObserver = new ResizeObserver(() => resize(viewer));
    viewer.resizeObserver.observe(element);
    resize(viewer);
    viewersByElement.set(element, viewer);
    requestAnimationFrame(() => frame(viewer));
    return true;
}

function resize(viewer) {
    const width = Math.max(viewer.element.clientWidth, 1);
    const height = Math.max(viewer.element.clientHeight, 1);
    viewer.renderer.setSize(width, height);
    viewer.camera.aspect = width / height;
    viewer.camera.updateProjectionMatrix();
    viewer.needsRender = true;
}

function frame(viewer) {
    if (viewer.disposed) {
        return;
    }
    if (viewer.tween) {
        advanceTween(viewer);
    }
    if (viewer.needsRender) {
        viewer.needsRender = false;
        viewer.controls.update();
        viewer.renderer.render(viewer.scene, viewer.camera);
        positionMarkers(viewer);
    }
    requestAnimationFrame(() => frame(viewer));
}

function advanceTween(viewer) {
    const tween = viewer.tween;
    const progress = Math.min((performance.now() - tween.startedAt) / tween.durationMilliseconds, 1);
    const eased = progress * progress * (3 - 2 * progress);
    viewer.camera.position.lerpVectors(tween.fromPosition, tween.toPosition, eased);
    viewer.controls.target.lerpVectors(tween.fromTarget, tween.toTarget, eased);
    viewer.controls.update();
    viewer.needsRender = true;
    if (progress >= 1) {
        viewer.tween = null;
    }
}

function moveCamera(viewer, position, target, animate) {
    if (!animate) {
        viewer.camera.position.copy(position);
        viewer.controls.target.copy(target);
        viewer.controls.update();
        viewer.needsRender = true;
        return;
    }
    viewer.tween = {
        startedAt: performance.now(), durationMilliseconds: 600,
        fromPosition: viewer.camera.position.clone(), toPosition: position,
        fromTarget: viewer.controls.target.clone(), toTarget: target,
    };
}

/** Loads the model and returns the names of the parts that were found. Rejects with a readable message. */
export async function loadModel(element, url, partNames) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        throw new Error('The viewer is not ready.');
    }
    if (viewer.model) {
        viewer.scene.remove(viewer.model);
        viewer.model = null;
    }
    viewer.parts.clear();

    const gltf = await new GLTFLoader().loadAsync(url);
    const model = gltf.scene;
    model.traverse(object => {
        if (object.isMesh) {
            // Own materials per mesh, so highlighting one part never changes another.
            object.material = Array.isArray(object.material) ? object.material.map(material => material.clone()) : object.material.clone();
        }
    });
    viewer.scene.add(model);
    viewer.model = model;

    for (const partName of partNames) {
        const node = model.getObjectByName(sanitizeNodeName(partName));
        if (node) {
            viewer.parts.set(partName, {
                node,
                originalWorldPosition: node.getWorldPosition(new THREE.Vector3()),
                worldCentre: new THREE.Box3().setFromObject(node).getCenter(new THREE.Vector3()),
            });
        }
    }

    const box = new THREE.Box3().setFromObject(model);
    box.getCenter(viewer.center);
    viewer.radius = Math.max(box.getSize(new THREE.Vector3()).length() / 2, 0.001);
    viewer.camera.near = viewer.radius / 100;
    viewer.camera.far = viewer.radius * 100;
    viewer.camera.updateProjectionMatrix();
    viewer.controls.maxDistance = viewer.radius * 20;
    standardView(element, 'iso', false);
    return [...viewer.parts.keys()];
}

/** front, back, left, right, top, bottom or iso. */
export function standardView(element, name, animate = true) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return;
    }
    const directions = {
        front: [0, 0, 1], back: [0, 0, -1], left: [-1, 0, 0], right: [1, 0, 0],
        top: [0, 1, 0.001], bottom: [0, -1, 0.001], iso: [1, 0.8, 1],
    };
    const direction = new THREE.Vector3(...(directions[name] ?? directions.iso)).normalize();
    const distance = viewer.radius / Math.sin(THREE.MathUtils.degToRad(viewer.camera.fov / 2)) * 1.05;
    moveCamera(viewer, viewer.center.clone().addScaledVector(direction, distance), viewer.center.clone(), animate);
}

/** Moves the explode slider's effect: 0 puts every part back, 1 moves parts away from the centre. */
export function setExplode(element, factor) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return;
    }
    viewer.explodeFactor = factor;
    for (const part of viewer.parts.values()) {
        const direction = part.worldCentre.clone().sub(viewer.center);
        if (direction.lengthSq() < 1e-12) {
            direction.set(0, 1, 0);
        }
        direction.normalize();
        const target = part.originalWorldPosition.clone().addScaledVector(direction, factor * viewer.radius * 0.9);
        part.node.position.copy(part.node.parent.worldToLocal(target));
        part.node.updateMatrixWorld(true);
    }
    viewer.needsRender = true;
}

export function setPartVisible(element, partName, isVisible) {
    const viewer = viewersByElement.get(element);
    const part = viewer?.parts.get(partName);
    if (part) {
        part.node.visible = isVisible;
        viewer.needsRender = true;
    }
}

function forEachMaterial(node, action) {
    node.traverse(object => {
        if (object.isMesh) {
            for (const material of Array.isArray(object.material) ? object.material : [object.material]) {
                action(material);
            }
        }
    });
}

/** Colours one part and fades the others. Pass null to clear. */
export function highlightPart(element, partName) {
    const viewer = viewersByElement.get(element);
    if (!viewer?.model) {
        return;
    }
    const focus = partName ? viewer.parts.get(partName) : null;
    forEachMaterial(viewer.model, material => {
        material.emissive?.setHex(0x000000);
        material.transparent = false;
        material.opacity = 1;
        material.needsUpdate = true;
    });
    if (focus) {
        forEachMaterial(viewer.model, material => {
            material.transparent = true;
            material.opacity = FADED_OPACITY;
        });
        forEachMaterial(focus.node, material => {
            material.emissive?.setHex(HIGHLIGHT_COLOUR);
            material.transparent = false;
            material.opacity = 1;
        });
    }
    viewer.highlighted = partName;
    viewer.needsRender = true;
}

/** Shows one annotation step: highlights its part and moves the camera to its view. */
export function showStep(element, highlightedPartName, cameraPosition, cameraTarget) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return;
    }
    highlightPart(element, highlightedPartName || null);
    const position = parseVector(cameraPosition);
    const target = parseVector(cameraTarget) ?? viewer.center.clone();
    if (position) {
        moveCamera(viewer, position, target, true);
    }
}

/** The current camera as "x,y,z" texts, so that an author can store it in an annotation. */
export function currentView(element) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return null;
    }
    const format = vector => [vector.x, vector.y, vector.z].map(number => Number(number.toFixed(3))).join(',');
    return { position: format(viewer.camera.position), target: format(viewer.controls.target) };
}

/** Draws numbered markers. Each marker calls dotNetReference.OnMarkerClicked(annotationId) when clicked. */
export function setMarkers(element, markers, dotNetReference) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return;
    }
    viewer.markerLayer.replaceChildren();
    viewer.markers = [];
    viewer.dotNetReference = dotNetReference;
    for (const markerData of markers) {
        const position = parseVector(markerData.anchorPosition);
        if (!position) {
            continue;
        }
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'model-viewer-marker';
        button.textContent = markerData.label;
        button.title = markerData.title;
        button.addEventListener('click', () => dotNetReference?.invokeMethodAsync('OnMarkerClicked', markerData.id));
        viewer.markerLayer.appendChild(button);
        viewer.markers.push({ position, button });
    }
    viewer.needsRender = true;
}

function positionMarkers(viewer) {
    const width = viewer.element.clientWidth;
    const height = viewer.element.clientHeight;
    for (const marker of viewer.markers) {
        const projected = marker.position.clone().project(viewer.camera);
        const isInFront = projected.z > -1 && projected.z < 1;
        marker.button.style.display = isInFront ? 'flex' : 'none';
        marker.button.style.left = `${(projected.x * 0.5 + 0.5) * width}px`;
        marker.button.style.top = `${(-projected.y * 0.5 + 0.5) * height}px`;
    }
}

export function disposeViewer(element) {
    const viewer = viewersByElement.get(element);
    if (!viewer) {
        return;
    }
    viewer.disposed = true;
    viewer.resizeObserver.disconnect();
    viewer.controls.dispose();
    viewer.scene.traverse(object => {
        if (object.isMesh) {
            object.geometry?.dispose();
            forEachMaterial(object, material => material.dispose());
        }
    });
    viewer.renderer.dispose();
    viewer.renderer.domElement.remove();
    viewer.markerLayer.remove();
    viewersByElement.delete(element);
}
