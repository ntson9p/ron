extends SceneTree

# Run with Godot .NET --path . --script res://tools/probe_estates.gd
const OUT = "res://build/meridian-probe/"
var game
var cam: Camera3D
var land: MeshInstance3D
var pads: MeshInstance3D
var lots = []

func _initialize():
    run.call_deferred()

func run():
    DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT))
    game = load("res://Battle.tscn").instantiate()
    root.add_child(game)
    cam = root.get_camera_3d()
    land = game.get_node("Lowlands")
    pads = game.get_node("Terraces")
    var k = InputEventKey.new()
    k.keycode = KEY_M
    k.pressed = true
    Input.parse_input_event(k)
    for j in 6:
        var ev = InputEventMouseButton.new()
        ev.position = root.get_visible_rect().size / 2
        ev.button_index = MOUSE_BUTTON_WHEEL_DOWN
        ev.pressed = true
        Input.parse_input_event(ev)
    for i in 60:
        await process_frame
        if cam.size>82: break
    game.set_process(false)
    for n in game.get_children():
        if n is VisualInstance3D or n is CanvasLayer: n.visible = false
    for n in game.get_children():
        if not (n is MultiMeshInstance3D and n.name.begins_with("Estate")): continue
        var group = n.multimesh
        var mat = group.mesh.material
        var id = mat.get_shader_parameter("paint").resource_path.get_file().get_basename()
        for i in group.visible_instance_count:
            var tr = group.get_instance_transform(i)
            var c = tr.origin - tr.basis.y * mat.get_shader_parameter("lift")
            lots.append({"name":id,"center":c,"tr":tr,"mesh":group.mesh,"plan":n.get_meta("plan"),
                "data":group.get_instance_custom_data(i),"tint":group.get_instance_color(i)})
    if lots.size() != 42:
        push_error("Expected 42 intact buildings, got "+str(lots.size()))
        quit(1)
        return
    await inspect()
    root.close_requested.emit()

func shot() -> Image:
    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    return root.get_texture().get_image()

func pixels(img: Image) -> int:
    var data = img.get_data()
    var stride = data.size() / (img.get_width()*img.get_height())
    var total = 0
    for i in range(0,data.size(),stride):
        if data[i]>128: total+=1
    return total

func inspect():
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_DISABLED
    root.size = Vector2i(720,672)
    await process_frame
    var panel = MultiMeshInstance3D.new()
    var mm = MultiMesh.new()
    mm.transform_format = MultiMesh.TRANSFORM_3D
    mm.use_custom_data=true
    mm.use_colors=true
    mm.instance_count=1
    panel.multimesh=mm
    panel.extra_cull_margin=12
    game.add_child(panel)
    var dark = StandardMaterial3D.new()
    dark.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
    dark.albedo_color=Color.BLACK
    dark.cull_mode=BaseMaterial3D.CULL_DISABLED
    var slab = MeshInstance3D.new()
    slab.mesh=PlaneMesh.new()
    slab.mesh.size=Vector2(80,80)
    slab.material_override=dark
    game.add_child(slab)
    var mask_shader=Shader.new()
    mask_shader.code=FileAccess.get_file_as_string("res://assets/estates/estate.gdshader").replace("ALBEDO=rgb*COLOR.rgb;","ALBEDO=vec3(1.);")
    var records = FileAccess.open(OUT+"measurements.csv",FileAccess.WRITE)
    records.store_line("building,x,z,top,free_px,flat_hidden_px,land_hidden_px,land_and_base_hidden_px,raised_plane_hidden_px")
    var missing=0
    var total=0
    for b in lots:
        var c: Vector3 = b.center
        cam.size=672.0*b.tr.basis.x.length()/512
        cam.position=b.tr.origin+cam.basis.z*151
        mm.mesh=b.mesh
        mm.set_instance_transform(0,b.tr)
        mm.set_instance_color(0,b.tint)
        mm.set_instance_custom_data(0,b.data)
        var mask=ShaderMaterial.new()
        mask.shader=mask_shader
        for param in ["paint","height_map","slope","lift","peak"]:
            mask.set_shader_parameter(param,b.mesh.material.get_shader_parameter(param))
        panel.material_override=mask
        land.material_override=dark
        pads.material_override=dark
        land.visible=false
        pads.visible=false
        slab.visible=false
        var orig = pixels(await shot())
        slab.position=c
        slab.visible=true
        var flat = pixels(await shot())
        slab.position.y+=.5
        var raised = pixels(await shot())
        slab.visible=false
        land.visible=true
        var ground = pixels(await shot())
        pads.visible=true
        var real = pixels(await shot())
        var row=[b.name,roundi(c.x),roundi(c.z),c.y,orig,orig-flat,orig-ground,orig-real,orig-raised]
        print(row)
        records.store_line(",".join(row))
        records.flush()
        if orig<5000 or flat>orig or real>orig or orig-raised<10 or raised<1000:
            push_error("Bad coverage "+str(row))
            quit(1)
            return
        missing+=orig-real
        total+=orig
        if real!=orig or c.x==-31 or c.x==34 or c.x==-56:
            land.material_override=null
            pads.material_override=null
            panel.material_override=null
            var img=await shot()
            img.save_png(OUT+b.name+str(roundi(c.x))+".png")
            # A literal horizontal plane at the deck elevation, with one metre
            # squares aligned to the model and a line at the outer stone edge.
            land.visible=false
            pads.visible=false
            slab.visible=true
            slab.position=c
            slab.rotation.y=-b.plan.z
            var ref=ShaderMaterial.new()
            ref.shader=Shader.new()
            ref.shader.code="""
shader_type spatial;
render_mode unshaded,cull_disabled;
uniform vec2 half_size;
varying vec2 local;
void vertex(){local=VERTEX.xz;}
void fragment(){
    vec2 grid=abs(fract(local+.5)-.5)/fwidth(local);
    float lines=1.-smoothstep(.24,1.15,min(grid.x,grid.y));
    float tile=mod(floor(local.x)+floor(local.y),2.);
    vec2 d=abs(local)-half_size;
    float edge=max(d.x,d.y);
    vec3 c=mix(vec3(.09,.16,.18),vec3(.12,.21,.24),tile);
    c+=vec3(.106,.093,.059)*step(edge,0.);
    c=mix(c,vec3(.34,.64,.61),.62*lines);
    ALBEDO=mix(c,vec3(1.,.707,.25),1.-smoothstep(.45,1.6,abs(edge)/max(fwidth(edge),.0001)));
}
"""
            ref.set_shader_parameter("half_size",Vector2(b.plan.x,b.plan.y)*b.tr.basis.x.length()*.5+Vector2(.24,.24))
            slab.material_override=ref
            var guide=await shot()
            guide.save_png(OUT+b.name+str(roundi(c.x))+"-grid.png")
            slab.material_override=dark
    print("Probe complete. Hidden pixels ",missing," / ",total)
    if missing>0:
        push_error("Unexpected occlusion of building pixels")
        quit(1)
