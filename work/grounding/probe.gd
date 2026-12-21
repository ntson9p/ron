extends SceneTree

# Standalone readout from the actual game. Run with the Godot .NET executable.
const OUT = "res://work/grounding/"
const LABELS = ["Castello","Basilica","Piazza","Windmill","Farmhouse","Exchange","Command post","Watchtower","Battery"]
const FEET = [.964,.967,.969,.963,.951,.944,.961,.98,.92]
var game
var cam: Camera3D
var land: MeshInstance3D
var lots = []

func _initialize():
    run.call_deferred()

func run():
    game = load("res://Battle.tscn").instantiate()
    root.add_child(game)
    cam = root.get_camera_3d()
    land = game.get_node("Lowlands")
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
    print("Camera ", cam.transform.basis, " size ",cam.size, " display ",root.size)
    print("Terrain ", land.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size())
    for n in game.get_children():
        if n is VisualInstance3D or n is CanvasLayer: n.visible = false
    for j in 2:
        var group = game.get_node("Estate"+str(j)).multimesh
        print(j, " / ", group.visible_instance_count, " sample ", group.get_instance_transform(0))
        for i in group.visible_instance_count:
            var tr = group.get_instance_transform(i)
            var data = group.get_instance_custom_data(i)
            var art = roundi(data.r*5)+6*j
            var w = tr.basis.x.x
            var c = tr.origin - Vector3(0,tr.basis.y.y*(FEET[art]-.5),.31*w)
            lots.append({"art":art,"name":LABELS[art],"w":w,"center":c,"tr":tr,"mesh":group.mesh,"data":data,"tint":group.get_instance_color(i)})
            print(LABELS[art], " ", c, " ",w)
    if lots.size() != 42:
        push_error("Expected 42 intact buildings")
        quit(1)
        return
    await inspect()
    print("Probe finished")
    root.close_requested.emit()

# This shader only replaces the terrain color for the diagnostic view.
const TEST_GROUND = """
shader_type spatial;
render_mode unshaded,cull_disabled;
uniform bool level = false;
uniform bool grid = false;
uniform vec3 datum;
uniform float width;
varying vec3 relative;
void vertex(){
    if(level) VERTEX.y=datum.y;
    relative = (VERTEX-datum) / width;
}
void fragment(){
    vec3 rgb=vec3(.028);
    if(grid){
        vec2 a=vec2(relative.x+relative.z,relative.z-relative.x)*4.;
        vec2 pos=abs(fract(a+.5)-.5)/max(fwidth(a),vec2(.00001));
        float line=1.-smoothstep(.25,1.0,min(pos.x,pos.y));
        float checker=mod(floor(a.x)+floor(a.y),2.);
        rgb=mix(vec3(.066,.112,.16),vec3(.103,.174,.214),checker);
        rgb*=clamp(1.+.58*relative.y,.42,1.4);
        rgb=mix(rgb,vec3(.29,.63,.67),line*.65);
        rgb=mix(rgb,vec3(.99,.72,.27),1.-smoothstep(.45,1.55,min(abs(a.x),abs(a.y))/max(fwidth(a.x),.0001)));
    }
    ALBEDO=rgb;
}
"""
var verts: PackedVector3Array
func elevation(x:float,z:float) -> float:
    var uv = (Vector2(x,z)+Vector2(88,88))*(184.0/176)
    var k = floori(uv.x)+185*floori(uv.y)
    var f = uv-uv.floor()
    if f.x+f.y<=1.0:
        return verts[k].y*(1-f.x-f.y)+verts[k+1].y*f.x+verts[k+185].y*f.y
    return verts[k+186].y*(f.x+f.y-1)+verts[k+1].y*(1-f.y)+verts[k+185].y*(1-f.x)

func shot() -> Image:
    # Settle transform and visibility changes before the framebuffer read.
    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    return root.get_texture().get_image()

func pixels(img: Image) -> int:
    # Only the building writes white. Everything else has red below 0.5.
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
    verts=land.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
    var grid = ShaderMaterial.new()
    grid.shader = Shader.new()
    grid.shader.code = TEST_GROUND
    var mask = ShaderMaterial.new()
    mask.shader = Shader.new()
    mask.shader.code = FileAccess.get_file_as_string("res://assets/aurelia/objects.gdshader").replace("ALBEDO=rgb*tint.rgb;","ALBEDO=vec3(1.);")
    var straight = ShaderMaterial.new()
    straight.shader = Shader.new()
    straight.shader.code = mask.shader.code.replace("abs(VERTEX.x)*.286","0.")
    var outline = ShaderMaterial.new()
    outline.shader = Shader.new()
    outline.shader.code = FileAccess.get_file_as_string("res://assets/aurelia/objects.gdshader").replace("abs(VERTEX.x)*.286","0.")
    var records = FileAccess.open(OUT+"measurements.csv",FileAccess.WRITE)
    records.store_line("building,x,z,card_width,center_y,mesh_center_y,lot_relief,front_relief,unobstructed_px,flat_hidden_px,terrain_hidden_px,no_fold_flat_hidden_px,no_fold_terrain_hidden_px,free_mask_changes_px")
    var views = {Vector2i(-31,-17):"west",Vector2i(50,-4):"east",Vector2i(22,-5):"tower",Vector2i(-41,-10):"piazza",Vector2i(-32,-6):"exchange",Vector2i(34,12):"basilica",Vector2i(2,45):"farm"}
    print("Probe resolution ",root.size)
    views[Vector2i(-56,4)]="ridge"
    views[Vector2i(-26,8)]="camp"
    views[Vector2i(53,27)]="mill"
    views[Vector2i(20,17)]="battery"
    for b in lots:
        var w: float = b.w
        var c: Vector3 = b.center
        cam.size=672.0*w/512
        cam.position=b.tr.origin+cam.basis.z*151
        mm.mesh=b.mesh
        mm.set_instance_transform(0,b.tr)
        mm.set_instance_color(0,b.tint)
        mm.set_instance_custom_data(0,b.data)
        grid.set_shader_parameter("datum",c)
        grid.set_shader_parameter("width",w)
        grid.set_shader_parameter("grid",false)
        mask.set_shader_parameter("sheet",b.mesh.material.get_shader_parameter("sheet"))
        straight.set_shader_parameter("sheet",b.mesh.material.get_shader_parameter("sheet"))
        outline.set_shader_parameter("sheet",b.mesh.material.get_shader_parameter("sheet"))
        panel.material_override=mask
        land.material_override=grid
        land.visible=false
        var original = await shot()
        var orig = pixels(original)
        land.visible=true
        grid.set_shader_parameter("level",true)
        var flat = pixels(await shot())
        grid.set_shader_parameter("level",false)
        var real = pixels(await shot())
        panel.material_override=straight
        var sn = pixels(await shot())
        grid.set_shader_parameter("level",true)
        var sf = pixels(await shot())
        land.visible=false
        var second = await shot()
        land.visible=true
        var a = original.get_data()
        var d = second.get_data()
        var changes=0
        for i in range(0,a.size(),a.size() / (720*672)):
            if (a[i]>128)!=(d[i]>128): changes+=1
        if orig<5000 or flat>orig or real>orig or changes>10:
            push_error("Inconsistent coverage "+str([b.name,orig,flat,real]))
            quit(1)
            return
        var heights: Array[float]=[]
        var front: Array[float]=[]
        for ix in range(-32,33):
            var dx = ix*w/80.0
            for iz in range(-32,33):
                if ix*ix+iz*iz<=32*32: heights.append(elevation(c.x+dx,c.z+iz*w/80.0))
            front.append(elevation(c.x+dx,c.z+.31*w-.286*absf(dx)/cam.basis.z.y))
        var row=[b.name,roundi(c.x),roundi(c.z),w,c.y,elevation(c.x,c.z),heights.max()-heights.min(),front.max()-front.min(),orig,orig-flat,orig-real,orig-sf,orig-sn,changes]
        print(row)
        records.store_line(",".join(row))
        var key = Vector2i(roundi(c.x),roundi(c.z))
        if not views.has(key): continue
        var pic = OUT+views[key]
        grid.set_shader_parameter("level",false)
        panel.material_override=null
        grid.set_shader_parameter("grid",true)
        await save_view(pic+"-land.png")
        grid.set_shader_parameter("level",true)
        await save_view(pic+"-flat.png")
        panel.material_override=outline
        await save_view(pic+"-straight.png")
        panel.material_override=null
        land.visible=false
        await save_view(pic+"-free.png")
        land.visible=true
        land.material_override=null
        await save_view(pic+"-soil.png")
    records.close()

func save_view(path: String):
    var frame = await shot()
    if frame.save_png(path)!=OK:
        push_error("Could not save "+path)
        quit(1)
