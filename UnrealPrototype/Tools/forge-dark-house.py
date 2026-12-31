"""Rebuild the original Dark House meshes in Blender 4.3 from UnrealPrototype.
blender -b --factory-startup --python-exit-code 1 --python Tools/forge-dark-house.py
Faces point toward Blender -Y. Pack the project's UEM1 metre-space vertices.
"""
import bpy
import math
import struct
from mathutils import Vector
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / 'SourceAssets' / 'DarkHouse'
OUT.mkdir(exist_ok=True, parents=True)
ink, steel, silver, gold, oxblood, red, hide, honey, cream, coal, jade, amber, skin, plum, purple, rose = range(16)
pieces = []


def part(c, scale, rotation=None):
    ob = bpy.context.object
    ob.scale = scale
    if rotation:
        ob.rotation_euler = rotation
    pieces.append((ob, c))
    return ob


def oval(pos, radii, color, rot=None, n=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n, ring_count=8, location=pos)
    return part(color, radii, rot)


def bar(a, b, r, color, end=None, n=10):
    a, b = Vector(a), Vector(b)
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=r if end is None else end,
                                    depth=(b-a).length, location=(a+b)*.5)
    return part(color, (1,1,1), (b-a).to_track_quat('Z','Y').to_euler())


def band(pos, size, color, top=.8, rot=None):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=1, radius2=top, depth=2, location=pos)
    return part(color, size, rot)


def write(name):
    bpy.context.view_layer.update()
    vertices = []
    for ob, c in pieces:
        ob.data.calc_loop_triangles()
        for tri in ob.data.loop_triangles:
            a,b,d = [ob.matrix_world @ ob.data.vertices[i].co for i in tri.vertices]
            normal=(b-a).cross(d-a).normalized()
            nx,ny,nz=[round(v*32767) for v in normal]
            for (x,y,z),(u,v) in zip((a,b,d),((.23,.20),(.77,.24),(.48,.82))):
                vertices.append(struct.pack('<6h2H',round(x*10000),round(z*10000),round(y*10000),
                                            nx,nz,ny,round((c+u)*65535/16),round(v*65535)))
    count=len(vertices)
    assert 0<count<65536
    payload=struct.pack('<4sII',b'UEM1',count,count)+b''.join(vertices)+struct.pack(f'<{count}H',*range(count))
    (OUT/(name+'.bytes')).write_bytes(payload)
    print('DARK HOUSE', name, count, count//3)
    pieces.clear()


def bow():
    # The limbs are recurved brass over blackened steel, with a split bowstring.
    bar((0,.24,0),(0,-.52,0),.052,hide,.031,8)
    bar((0,.05,.04),(0,-.65,.04),.014,silver)
    bar((0,-.65,.04),(0,-.75,.04),.036,jade,0,5)
    bar((0,.12,0),(0,.22,-.17),.042,hide,.035)
    for s in (-1,1):
        limb=[(0,-.35,0),(.18*s,-.41,.03),(.32*s,-.32,.08),(.44*s,-.16,.025),(.51*s,-.22,.06)]
        for i in range(4):
            bar(limb[i],limb[i+1],.035-i*.005,gold if i%2 else steel,.029-i*.005,6)
            oval(limb[i],(.039,.039,.039),gold,n=8)
        bar(limb[-1],(0,.11,.047),.004,cream)
        bar((.032*s,-.025,.04),(.039*s,-.055,.15),.012,gold,.006)
    for y in (.16,.07,-.19,-.32,-.5):
        bar((0,y,0),(0,y-.025,0),.055,gold,.055,8)
    oval((0,-.28,.074),(.047,.068,.04),jade)


bow()
write('DarkCrossbow')

# Joanna: high-collared court dress, fitted leather corset, wavy locks and bent hat.
for side in (-1,1):
    x=.115*side
    oval((x,-.065,.08),(.092,.161,.078),ink)
    band((x,0,.24),(.08,.084,.16),hide)
    # Separate folds carry gold hems around the skirt.
    for i in range(6):
        a=(i+.5)*math.pi/6
        dx,dy=side*math.sin(a),math.cos(a)
        foot=(.376*dx,.31*dy+.08,.126-.06*dy)
        hip=(.141*dx,.13*dy,.98)
        bar(foot,hip,.117,plum if i%2 else purple,.052)
        bar(foot,Vector(foot).lerp(Vector(hip),.025),.119,gold,.117)
    bar((side*.4,.26,.115),(side*.168,.092,1.43),.12,oxblood,.07)
band((0,.042,.552),(.437,.373,.412),plum,.46)
band((0,0,.98),(.226,.175,.146),plum,.72)
band((0,0,1.206),(.159,.131,.17),hide,1.39)
band((0,0,1.056),(.189,.157,.025),gold,.96)
band((0,0,1.385),(.229,.185,.054),purple,.66)
band((0,.04,1.48),(.155,.121,.092),plum,1.41)
bar((0,0,1.385),(0,0,1.55),.075,skin)
for i in range(5):
    z=1.09+.051*i
    for side in (-1,1):
        bar((.044*side,-.144-.008*i,z),(-.044*side,-.155-.008*i,z+.05),.005,gold)
for side in (-1,1):
    bar((side*.1,-.15,1.1),(side*.16,-.138,1.376),.014,gold)
    bar((side*.234,0,1.39),(side*.337,.008,1.104),.082,plum,.062)
    oval((.246*side,0,1.38),(.106,.133,.119),purple)
    band((.267*side,0,1.324),(.104,.129,.013),gold)
    bar((.337*side,0,1.12),(.362*side,-.142,.907),.067,purple,.116)
    bar((.36*side,-.133,.928),(.362*side,-.156,.9),.116,gold)
    oval((.362*side,-.17,.862),(.062,.066,.086),hide)
    # Six-petal ivory blossoms on each shoulder.
    for i in range(6):
        a=i*math.tau/6
        oval((side*.231+.027*math.cos(a),-.13,1.388+.026*math.sin(a)),(.017,.011,.022),cream,n=8)
    oval((side*.231,-.142,1.388),(.016,)*3,gold,n=8)
oval((0,-.183,1.386),(.053,.027,.063),gold)
oval((0,-.206,1.392),(.031,.018,.042),jade)
# Stylised face, dark curls and moon-shaped ornament.
oval((0,.035,1.619),(.155,.138,.176),coal,n=16)
oval((0,-.038,1.603),(.124,.124,.155),skin,n=20)
oval((0,-.158,1.58),(.014,.019,.021),skin,n=8)
oval((0,-.149,1.546),(.038,.009,.009),rose,n=10)
for side in (-1,1):
    oval((side*.049,-.151,1.624),(.026,.010,.012),cream,n=12)
    oval((side*.05,-.163,1.624),(.011,.005,.011),hide,n=12)
    oval((side*.05,-.167,1.624),(.006,.004,.008),coal,n=10)
    bar((.017*side,-.158,1.654),(.078*side,-.141,1.667),.006,ink,.004)
    for k in range(3):
        for j in range(8):
            x=side*(.123+.009*j+.015*math.sin(1.7*j+k))
            oval((x,.054*k-.09,1.707-.069*j),(.043,.047,.093),coal if k!=1 else ink,
                 (0,.26*math.sin(j*1.7),0),8)
# Tilted brim and crooked peak.
band((0,0,1.758),(.447,.39,.021),plum,.98,(0,-.09,0))
band((0,0,1.754),(.45,.394,.007),gold,.99,(0,-.09,0))
band((0,0,1.886),(.224,.21,.139),purple,.58)
band((0,0,1.804),(.221,.206,.038),oxblood,.9)
bar((0,0,2.0),(.105,.026,2.166),.136,plum,.083)
bar((.105,.026,2.166),(.297,.054,2.128),.086,purple,.032)
bar((.297,.054,2.128),(.341,.052,2.033),.034,plum,0)
oval((.339,.052,2.012),(.021,)*3,gold,n=10)
for i in range(10):
    a=1.04+4.2*i/10
    b=a+.42
    bar((.067*math.cos(a),-.214,1.843+.067*math.sin(a)),
        (.067*math.cos(b),-.214,1.843+.067*math.sin(b)),.012,gold)
write('Joanna')

# Kluska: black-and-tan hound with tan eyebrows, a brass collar and a heart tag.
oval((0,.04,.47),(.17,.398,.209),coal)
oval((0,-.176,.485),(.192,.197,.235),coal)
oval((0,-.293,.49),(.108,.103,.185),honey)
for s in (-1,1):
    for rear in (False,True):
        y=.27 if rear else -.183
        x=s*.127
        oval((x,y,.353),(.086,.119,.182),ink)
        bar((x,y,.32),(x,y+.033,.08),.068,hide,.042)
        oval((x,y-.008,.06),(.065,.092,.057),honey)
        for k in (-1,0,1):
            oval((x+k*.031,y-.079,.049),(.022,.038,.03),honey,n=8)
bar((0,.315,.48),(.07,.55,.586),.049,ink,.04)
bar((.07,.55,.586),(.126,.66,.771),.041,hide,.026)
bar((.126,.66,.771),(.084,.66,.843),.03,coal,.014)
bar((0,-.155,.442),(0,-.265,.713),.16,ink,.137)
band((0,-.228,.626),(.18,.158,.038),red,1,(.25,0,0))
for i in range(12):
    a=i*math.tau/12
    oval((.18*math.cos(a),-.225+.158*math.sin(a),.626+.038*math.sin(a)),(.015,)*3,gold,n=8)
for s in (-1,1):
    oval((s*.018,-.393,.575),(.025,.013,.024),gold,n=8)
bar((0,-.393,.575),(0,-.395,.52),.039,gold,0,5)
oval((0,-.287,.775),(.159,.164,.158),hide,n=16)
oval((0,-.41,.72),(.099,.182,.082),hide)
oval((0,-.574,.752),(.069,.048,.045),coal)
# Closed mouth keeps the muzzle close to the reference photograph.
bar((-.038,-.549,.681),(.038,-.549,.681),.006,ink)
for s in (-1,1):
    oval((s*.189,-.248,.784),(.064,.094,.156),coal,(.08,-s*.58,0))
    oval((s*.085,-.414,.81),(.034,.024,.037),hide)
    oval((s*.086,-.435,.81),(.023,.014,.028),coal)
    oval((s*.08,-.447,.824),(.009,.006,.009),cream,n=8)
    oval((s*.084,-.389,.866),(.041,.025,.021),honey,(0,s*.14,0))
write('Kluska')
