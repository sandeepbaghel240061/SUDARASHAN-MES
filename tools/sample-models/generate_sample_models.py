#!/usr/bin/env python3
"""Generates sample GLB (binary glTF 2.0) assemblies for testing the MES 3D viewer.

Every part is its own named node with its own mesh and material, so explode view and
part highlighting can be tried. Units are metres, Y is up.

Usage:  python3 generate_sample_models.py [output_directory]
Needs:  numpy
"""
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np


# ---------------------------------------------------------------- geometry builders

class MeshData:
    """Triangle mesh with positions, normals and indices (flat arrays of float32/uint32)."""

    def __init__(self, positions, normals, indices):
        self.positions = np.asarray(positions, dtype=np.float32).reshape(-1, 3)
        self.normals = np.asarray(normals, dtype=np.float32).reshape(-1, 3)
        self.indices = np.asarray(indices, dtype=np.uint32).reshape(-1)

    def transformed(self, translation=(0, 0, 0), rotation_degrees=(0, 0, 0)):
        rotation = rotation_matrix(rotation_degrees)
        new_positions = self.positions @ rotation.T + np.asarray(translation, dtype=np.float32)
        new_normals = self.normals @ rotation.T
        return MeshData(new_positions, new_normals, self.indices)


def rotation_matrix(rotation_degrees):
    angle_x, angle_y, angle_z = [math.radians(value) for value in rotation_degrees]
    matrix_x = np.array([[1, 0, 0], [0, math.cos(angle_x), -math.sin(angle_x)], [0, math.sin(angle_x), math.cos(angle_x)]])
    matrix_y = np.array([[math.cos(angle_y), 0, math.sin(angle_y)], [0, 1, 0], [-math.sin(angle_y), 0, math.cos(angle_y)]])
    matrix_z = np.array([[math.cos(angle_z), -math.sin(angle_z), 0], [math.sin(angle_z), math.cos(angle_z), 0], [0, 0, 1]])
    return (matrix_z @ matrix_y @ matrix_x).astype(np.float32)


def merge(*meshes):
    positions, normals, indices = [], [], []
    vertex_offset = 0
    for mesh in meshes:
        positions.append(mesh.positions)
        normals.append(mesh.normals)
        indices.append(mesh.indices + vertex_offset)
        vertex_offset += len(mesh.positions)
    return MeshData(np.concatenate(positions), np.concatenate(normals), np.concatenate(indices))


def make_box(size_x, size_y, size_z, center=(0, 0, 0)):
    half = np.array([size_x, size_y, size_z]) / 2.0
    faces = [  # (normal, u axis, v axis)
        ((1, 0, 0), (0, 0, -1), (0, 1, 0)), ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),
        ((0, 1, 0), (1, 0, 0), (0, 0, -1)), ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
        ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (-1, 0, 0), (0, 1, 0)),
    ]
    positions, normals, indices = [], [], []
    for face_normal, u_axis, v_axis in faces:
        normal, u_vector, v_vector = np.array(face_normal), np.array(u_axis), np.array(v_axis)
        base_index = len(positions)
        for corner_u, corner_v in [(-1, -1), (1, -1), (1, 1), (-1, 1)]:
            positions.append((normal + corner_u * u_vector + corner_v * v_vector) * half + center)
            normals.append(normal)
        indices += [base_index, base_index + 1, base_index + 2, base_index, base_index + 2, base_index + 3]
    return MeshData(positions, normals, indices)


def make_cylinder(radius, height, segments=48, inner_radius=0.0, center=(0, 0, 0)):
    """Cylinder along Y. With inner_radius > 0 it becomes a hollow tube (bushing, ring, pipe)."""
    positions, normals, indices = [], [], []
    half_height = height / 2.0

    def add_ring_surface(ring_radius, normal_sign, side_normal_scale):
        base_index = len(positions)
        for segment in range(segments + 1):
            angle = 2 * math.pi * segment / segments
            direction = (math.cos(angle), 0.0, math.sin(angle))
            for y_value in (-half_height, half_height):
                positions.append((direction[0] * ring_radius, y_value, direction[2] * ring_radius))
                normals.append((direction[0] * side_normal_scale, 0, direction[2] * side_normal_scale))
        for segment in range(segments):
            first = base_index + segment * 2
            if normal_sign > 0:
                indices.extend([first, first + 1, first + 2, first + 1, first + 3, first + 2])
            else:
                indices.extend([first, first + 2, first + 1, first + 1, first + 2, first + 3])

    def add_cap(y_value, normal_y):
        base_index = len(positions)
        for segment in range(segments + 1):
            angle = 2 * math.pi * segment / segments
            for ring_radius in (inner_radius, radius):
                positions.append((math.cos(angle) * ring_radius, y_value, math.sin(angle) * ring_radius))
                normals.append((0, normal_y, 0))
        for segment in range(segments):
            first = base_index + segment * 2
            if normal_y > 0:
                indices.extend([first, first + 1, first + 3, first, first + 3, first + 2])
            else:
                indices.extend([first, first + 3, first + 1, first, first + 2, first + 3])

    add_ring_surface(radius, +1, +1)
    add_cap(half_height, +1)
    add_cap(-half_height, -1)
    if inner_radius > 0:
        add_ring_surface(inner_radius, -1, -1)
    return MeshData(positions, normals, indices).transformed(translation=center)


def make_hex_prism(across_corners_radius, height, center=(0, 0, 0)):
    """Hexagonal prism along Y (bolt head / nut)."""
    return make_cylinder(across_corners_radius, height, segments=6, center=center)


def make_sphere(radius, segments=32, rings=16, center=(0, 0, 0)):
    positions, normals, indices = [], [], []
    for ring in range(rings + 1):
        polar = math.pi * ring / rings
        for segment in range(segments + 1):
            azimuth = 2 * math.pi * segment / segments
            direction = (math.sin(polar) * math.cos(azimuth), math.cos(polar), math.sin(polar) * math.sin(azimuth))
            positions.append(tuple(component * radius + offset for component, offset in zip(direction, center)))
            normals.append(direction)
    for ring in range(rings):
        for segment in range(segments):
            first = ring * (segments + 1) + segment
            second = first + segments + 1
            indices.extend([first, first + 1, second, second, first + 1, second + 1])
    return MeshData(positions, normals, indices)


def make_gear(outer_radius, root_radius, tooth_count, width, bore_radius):
    """Spur gear along Y: simple trapezoid teeth, flat shaded, with a bore."""
    positions, normals, indices = [], [], []
    outline = []
    for tooth in range(tooth_count):
        base_angle = 2 * math.pi * tooth / tooth_count
        step = 2 * math.pi / tooth_count
        for fraction, radius in [(0.00, root_radius), (0.25, outer_radius), (0.55, outer_radius), (0.80, root_radius)]:
            angle = base_angle + fraction * step
            outline.append((math.cos(angle), math.sin(angle), radius))
    half_width = width / 2.0
    count = len(outline)

    def add_quad(point_a, point_b, point_c, point_d, normal):
        base_index = len(positions)
        positions.extend([point_a, point_b, point_c, point_d])
        normals.extend([normal] * 4)
        indices.extend([base_index, base_index + 1, base_index + 2, base_index, base_index + 2, base_index + 3])

    for index in range(count):
        cos_a, sin_a, radius_a = outline[index]
        cos_b, sin_b, radius_b = outline[(index + 1) % count]
        point_a_low = (cos_a * radius_a, -half_width, sin_a * radius_a)
        point_b_low = (cos_b * radius_b, -half_width, sin_b * radius_b)
        point_b_high = (cos_b * radius_b, half_width, sin_b * radius_b)
        point_a_high = (cos_a * radius_a, half_width, sin_a * radius_a)
        edge = np.array(point_b_low) - np.array(point_a_low)
        side_normal = np.cross(edge, (0, 1, 0))
        side_normal = side_normal / (np.linalg.norm(side_normal) or 1.0)
        add_quad(point_a_low, point_b_low, point_b_high, point_a_high, tuple(-side_normal))
        # top and bottom faces between outline edge and bore
        for y_value, normal_y in ((half_width, 1), (-half_width, -1)):
            outer_a = (cos_a * radius_a, y_value, sin_a * radius_a)
            outer_b = (cos_b * radius_b, y_value, sin_b * radius_b)
            inner_a = (cos_a * bore_radius, y_value, sin_a * bore_radius)
            inner_b = (cos_b * bore_radius, y_value, sin_b * bore_radius)
            if normal_y > 0:
                add_quad(inner_a, inner_b, outer_b, outer_a, (0, 1, 0))
            else:
                add_quad(inner_a, outer_a, outer_b, inner_b, (0, -1, 0))
        # bore wall
        bore_a_low = (cos_a * bore_radius, -half_width, sin_a * bore_radius)
        bore_b_low = (cos_b * bore_radius, -half_width, sin_b * bore_radius)
        bore_b_high = (cos_b * bore_radius, half_width, sin_b * bore_radius)
        bore_a_high = (cos_a * bore_radius, half_width, sin_a * bore_radius)
        add_quad(bore_a_low, bore_a_high, bore_b_high, bore_b_low, (-cos_a, 0, -sin_a))
    mesh = MeshData(positions, normals, indices)
    return mesh


# ---------------------------------------------------------------- glTF writer

class GlbBuilder:
    """Collects named parts (mesh + material) and writes a GLB file."""

    def __init__(self, asset_name):
        self.asset_name = asset_name
        self.binary_chunks = []
        self.binary_length = 0
        self.buffer_views = []
        self.accessors = []
        self.meshes = []
        self.materials = []
        self.nodes = []

    def _add_buffer_view(self, data, target):
        padding = (-self.binary_length) % 4
        if padding:
            self.binary_chunks.append(b"\0" * padding)
            self.binary_length += padding
        self.buffer_views.append({"buffer": 0, "byteOffset": self.binary_length, "byteLength": len(data), "target": target})
        self.binary_chunks.append(data)
        self.binary_length += len(data)
        return len(self.buffer_views) - 1

    def _add_accessor(self, array, component_type, accessor_type, target, with_bounds=False):
        view_index = self._add_buffer_view(array.tobytes(), target)
        accessor = {"bufferView": view_index, "componentType": component_type, "count": int(len(array)), "type": accessor_type}
        if with_bounds:
            accessor["min"] = [float(value) for value in array.min(axis=0)]
            accessor["max"] = [float(value) for value in array.max(axis=0)]
        self.accessors.append(accessor)
        return len(self.accessors) - 1

    def add_part(self, part_name, mesh, color_rgb, metallic=0.2, roughness=0.6, alpha=1.0):
        material = {
            "name": f"{part_name} material",
            "pbrMetallicRoughness": {"baseColorFactor": [*color_rgb, alpha], "metallicFactor": metallic, "roughnessFactor": roughness},
            "doubleSided": True,
        }
        if alpha < 1.0:
            material["alphaMode"] = "BLEND"
        self.materials.append(material)
        position_accessor = self._add_accessor(mesh.positions, 5126, "VEC3", 34962, with_bounds=True)
        normal_accessor = self._add_accessor(mesh.normals, 5126, "VEC3", 34962)
        index_accessor = self._add_accessor(mesh.indices, 5125, "SCALAR", 34963)
        self.meshes.append({
            "name": part_name,
            "primitives": [{"attributes": {"POSITION": position_accessor, "NORMAL": normal_accessor},
                            "indices": index_accessor, "material": len(self.materials) - 1}],
        })
        self.nodes.append({"name": part_name, "mesh": len(self.meshes) - 1})

    def write(self, output_path):
        root_node = {"name": self.asset_name, "children": list(range(len(self.nodes)))}
        document = {
            "asset": {"version": "2.0", "generator": "SUDARASHAN-MES sample model generator"},
            "scene": 0,
            "scenes": [{"nodes": [len(self.nodes)]}],
            "nodes": self.nodes + [root_node],
            "meshes": self.meshes,
            "materials": self.materials,
            "accessors": self.accessors,
            "bufferViews": self.buffer_views,
            "buffers": [{"byteLength": self.binary_length}],
        }
        json_bytes = json.dumps(document, separators=(",", ":")).encode("utf-8")
        json_bytes += b" " * ((-len(json_bytes)) % 4)
        binary_bytes = b"".join(self.binary_chunks)
        binary_bytes += b"\0" * ((-len(binary_bytes)) % 4)
        total_length = 12 + 8 + len(json_bytes) + 8 + len(binary_bytes)
        with open(output_path, "wb") as output_file:
            output_file.write(struct.pack("<III", 0x46546C67, 2, total_length))
            output_file.write(struct.pack("<II", len(json_bytes), 0x4E4F534A))
            output_file.write(json_bytes)
            output_file.write(struct.pack("<II", len(binary_bytes), 0x004E4942))
            output_file.write(binary_bytes)


# ---------------------------------------------------------------- sample assemblies

STEEL = (0.62, 0.64, 0.68)
DARK_STEEL = (0.25, 0.27, 0.30)
BRASS = (0.80, 0.62, 0.25)
BLUE_CAST = (0.10, 0.35, 0.70)
RED = (0.75, 0.12, 0.10)
GREEN = (0.15, 0.55, 0.25)
ORANGE = (0.95, 0.50, 0.10)
BLACK_RUBBER = (0.08, 0.08, 0.08)
ALUMINIUM = (0.78, 0.80, 0.83)


def build_centrifugal_pump(output_path):
    """Pump on a base plate. Shaft axis is X; parts are spread so explode view reads clearly."""
    builder = GlbBuilder("Centrifugal pump assembly")
    along_x = (0, 0, 90)  # rotates a Y-axis cylinder onto the X axis
    builder.add_part("Base plate", make_box(0.90, 0.04, 0.40, center=(0, 0.02, 0)), DARK_STEEL, 0.5, 0.5)
    builder.add_part("Pump housing", make_cylinder(0.16, 0.20, 64, inner_radius=0.12).transformed((0.05, 0.26, 0), along_x), BLUE_CAST, 0.3, 0.5)
    builder.add_part("Inlet flange", make_cylinder(0.09, 0.03, 48, inner_radius=0.05).transformed((-0.07, 0.26, 0), along_x), BLUE_CAST, 0.3, 0.5)
    builder.add_part("Discharge pipe", make_cylinder(0.04, 0.22, 32, inner_radius=0.03).transformed((0.05, 0.43, 0), (0, 0, 0)), BLUE_CAST, 0.3, 0.5)
    builder.add_part("Impeller", make_cylinder(0.10, 0.08, 10, inner_radius=0.025).transformed((0.05, 0.26, 0), along_x), BRASS, 0.8, 0.3)
    builder.add_part("Shaft", make_cylinder(0.02, 0.60, 32).transformed((0.20, 0.26, 0), along_x), STEEL, 0.9, 0.2)
    builder.add_part("Rear cover", make_cylinder(0.16, 0.04, 64).transformed((0.17, 0.26, 0), along_x), ALUMINIUM, 0.7, 0.4)
    builder.add_part("Shaft seal", make_cylinder(0.035, 0.03, 32, inner_radius=0.02).transformed((0.15, 0.26, 0), along_x), BLACK_RUBBER, 0.0, 0.9)
    builder.add_part("Motor", make_cylinder(0.13, 0.30, 48).transformed((0.40, 0.26, 0), along_x), GREEN, 0.4, 0.5)
    builder.add_part("Coupling guard", make_cylinder(0.07, 0.10, 32, inner_radius=0.06).transformed((0.28, 0.26, 0), along_x), ORANGE, 0.1, 0.7)
    bolt_head = make_hex_prism(0.012, 0.012)
    bolt_shank = make_cylinder(0.006, 0.05)
    bolt_angles = [math.radians(45 + 90 * index) for index in range(4)]
    bolt_meshes = []
    for angle in bolt_angles:
        offset_y = 0.26 + 0.13 * math.sin(angle)
        offset_z = 0.13 * math.cos(angle)
        bolt_meshes.append(merge(bolt_head.transformed((0, 0.03, 0)), bolt_shank).transformed((0.20, offset_y, offset_z), along_x))
    for index, bolt_mesh in enumerate(bolt_meshes, start=1):
        builder.add_part(f"Cover bolt {index}", bolt_mesh, DARK_STEEL, 0.9, 0.3)
    builder.write(output_path)


def build_gearbox(output_path):
    """Two-stage spur gearbox. Gear and shaft axes are Z, so the view faces the gear teeth."""
    builder = GlbBuilder("Two-stage gearbox")
    along_z = (90, 0, 0)
    builder.add_part("Gearbox housing base", make_box(0.50, 0.04, 0.30, center=(0, 0.02, 0)), DARK_STEEL, 0.5, 0.5)
    builder.add_part("Housing back wall", make_box(0.50, 0.30, 0.02, center=(0, 0.19, -0.08)), BLUE_CAST, 0.3, 0.5)
    builder.add_part("Housing cover plate", make_box(0.50, 0.30, 0.02, center=(0, 0.19, 0.12)), (0.4, 0.6, 0.9), 0.3, 0.4, alpha=0.35)
    input_gear_center = (-0.12, 0.19)
    output_gear_center = (0.04, 0.19)
    builder.add_part("Input shaft", make_cylinder(0.015, 0.34).transformed((input_gear_center[0], input_gear_center[1], 0.03), along_z), STEEL, 0.9, 0.2)
    builder.add_part("Input pinion", make_gear(0.045, 0.036, 12, 0.04, 0.015).transformed((input_gear_center[0], input_gear_center[1], 0.0), (90, 0, 0)), BRASS, 0.8, 0.3)
    builder.add_part("Idler gear", make_gear(0.085, 0.075, 24, 0.04, 0.015).transformed((-0.03, 0.19, 0.0), (90, 0, 0)), ORANGE, 0.6, 0.4)
    builder.add_part("Idler shaft", make_cylinder(0.015, 0.20).transformed((-0.03, 0.19, 0.0), along_z), STEEL, 0.9, 0.2)
    builder.add_part("Output pinion", make_gear(0.04, 0.032, 12, 0.04, 0.015).transformed((0.04, 0.19, 0.045), (90, 0, 0)), BRASS, 0.8, 0.3)
    builder.add_part("Output gear", make_gear(0.10, 0.09, 30, 0.04, 0.02).transformed((0.04 + 0.13, 0.19, 0.045), (90, 0, 0)), RED, 0.6, 0.4)
    builder.add_part("Output shaft", make_cylinder(0.02, 0.30).transformed((0.17, 0.19, 0.04), along_z), STEEL, 0.9, 0.2)
    builder.add_part("Input bearing", make_cylinder(0.035, 0.03, 32, inner_radius=0.016).transformed((input_gear_center[0], input_gear_center[1], -0.05), along_z), BLACK_RUBBER, 0.5, 0.5)
    builder.add_part("Output bearing", make_cylinder(0.04, 0.03, 32, inner_radius=0.021).transformed((0.17, 0.19, -0.05), along_z), BLACK_RUBBER, 0.5, 0.5)
    builder.add_part("Oil filler cap", make_hex_prism(0.02, 0.02, center=(0.0, 0.355, -0.08)), BRASS, 0.8, 0.3)
    builder.write(output_path)


def build_assembly_fixture(output_path):
    """Pneumatic clamping fixture holding a workpiece; good for operation work-instruction annotations."""
    builder = GlbBuilder("Clamping fixture")
    builder.add_part("Fixture base plate", make_box(0.50, 0.03, 0.35, center=(0, 0.015, 0)), DARK_STEEL, 0.6, 0.5)
    builder.add_part("Locating block left", make_box(0.04, 0.06, 0.12, center=(-0.12, 0.06, -0.08)), ALUMINIUM, 0.7, 0.4)
    builder.add_part("Locating block right", make_box(0.04, 0.06, 0.12, center=(0.12, 0.06, -0.08)), ALUMINIUM, 0.7, 0.4)
    builder.add_part("Locating pin left", make_cylinder(0.008, 0.05, center=(-0.12, 0.115, -0.08)), BRASS, 0.9, 0.2)
    builder.add_part("Locating pin right", make_cylinder(0.008, 0.05, center=(0.12, 0.115, -0.08)), BRASS, 0.9, 0.2)
    builder.add_part("Workpiece", make_box(0.30, 0.04, 0.16, center=(0, 0.095, 0.0)), (0.85, 0.85, 0.88), 0.9, 0.25)
    builder.add_part("Clamp bracket", make_box(0.30, 0.20, 0.03, center=(0, 0.13, 0.17)), BLUE_CAST, 0.3, 0.5)
    builder.add_part("Pneumatic cylinder", make_cylinder(0.04, 0.16).transformed((0, 0.22, 0.12), (90, 0, 0)), GREEN, 0.5, 0.4)
    builder.add_part("Piston rod", make_cylinder(0.01, 0.12).transformed((0, 0.22, 0.04), (90, 0, 0)), STEEL, 0.95, 0.15)
    builder.add_part("Clamp pad", make_box(0.10, 0.03, 0.02, center=(0, 0.22, 0.0)), RED, 0.1, 0.8)
    builder.add_part("Safety light sensor", make_sphere(0.02, center=(0.2, 0.06, 0.12)), ORANGE, 0.2, 0.5)
    builder.add_part("Air supply fitting", make_hex_prism(0.015, 0.03, center=(0, 0.22, 0.215)), BRASS, 0.8, 0.3)
    builder.write(output_path)


def main():
    output_directory = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent / "output"
    output_directory.mkdir(parents=True, exist_ok=True)
    builders = {
        "centrifugal-pump-assembly.glb": build_centrifugal_pump,
        "two-stage-gearbox.glb": build_gearbox,
        "clamping-fixture.glb": build_assembly_fixture,
    }
    for file_name, build_function in builders.items():
        output_path = output_directory / file_name
        build_function(output_path)
        print(f"{output_path}  {output_path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    main()
