"""Export graybox replacement props from Blender to FBX files Unity imports with the right axes and scale.

Usage:  blender -b props.blend --python export_props_for_unity.py -- <output_dir>

Every top-level collection whose name starts with "Prop_" becomes <output_dir>/<name>.fbx (meshes only).
Drop the files in Assets/_Project/3D/Environments/<level>/ and swap them for the graybox blocks.
"""
import os
import sys

import bpy

PREFIX = "Prop_"


def main():
    if "--" not in sys.argv or len(sys.argv) <= sys.argv.index("--") + 1:
        raise SystemExit("Usage: blender -b file.blend --python export_props_for_unity.py -- <output_dir>")
    output_dir = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    os.makedirs(output_dir, exist_ok=True)

    for collection in bpy.context.scene.collection.children:
        if not collection.name.startswith(PREFIX):
            continue
        bpy.ops.object.select_all(action="DESELECT")
        meshes = [item for item in collection.all_objects if item.type == "MESH"]
        for item in meshes:
            item.select_set(True)
        if not meshes:
            continue
        path = os.path.join(output_dir, collection.name + ".fbx")
        # Unity: Y up, -Z forward; FBX_SCALE_ALL keeps 1 Blender metre = 1 Unity unit without a scaled root.
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                                 apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                                 bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)
        print("exported", path)


main()
