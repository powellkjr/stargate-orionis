"""Start the already-installed MCP add-on in a fresh Blender session."""
import bpy

if not hasattr(bpy.types.Scene, "blendermcp_port"):
    bpy.ops.preferences.addon_enable(module="blender_mcp")
bpy.context.scene.name = "Meshy Furniture Working Session"
bpy.context.scene.blendermcp_port = 9876
bpy.ops.blendermcp.start_server()
print("Meshy furniture working session: existing Blender MCP enabled on 9876", flush=True)
