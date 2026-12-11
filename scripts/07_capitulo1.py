"""Personajes del capitulo 1: Xoknaay (abeja melipona), la abuela Ix Kaab, un alux, Don Chuy y un buho
mensajero. El guion no describe su aspecto: es propuesta.
Uso: blender -b -P 07_capitulo1.py"""
import math, os, sys
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from piezas import *

PIEL = (0.46, 0.21, 0.10)


def cara(nombre, c, r, ojo_x, ojo_z, tam, boca_z, labio, cejas, ceja_z):
    ojos(c, r, ojo_x, ojo_z, tam, nombre=nombre)
    pts = []
    for k in range(11):
        x = -0.05 + 0.10 * k / 10
        p, n = frente(c, r, x, boca_z + 0.018 * (x / 0.05) ** 2)
        pts.append(p + n * 0.003)
    curva("boca", pts, 0.007, labio, "head", [0.35 + 0.65 * math.sin(math.pi * i / 10) for i in range(11)])
    for s in (1, -1):
        ceja = []
        for k in range(6):
            t = k / 5
            p, n = frente(c, r, (ojo_x - 0.035 + 0.07 * t) * s, ceja_z + 0.012 * math.sin(math.pi * t))
            ceja.append(p + n * 0.005)
        curva("ceja", ceja, 0.007, cejas, "head")


def humanoide_huesos(alto_hombro, alto_cabeza, ancho):
    return [("root", None, (0, 0, 0), (0, 0, 0.1)),
            ("spine", "root", (0, 0, alto_hombro * 0.55), (0, 0, alto_cabeza)),
            ("head", "spine", (0, 0, alto_cabeza), (0, 0, alto_cabeza + 0.4)),
            ("arm.L", "spine", (ancho, 0, alto_hombro), (ancho + 0.12, -0.03, alto_hombro - 0.2)),
            ("arm.R", "spine", (-ancho, 0, alto_hombro), (-ancho - 0.12, -0.03, alto_hombro - 0.2))]


# =============== abeja Xoknaay ===============
def abeja():
    nuevo()
    miel = material("A_Miel", (0.95, 0.50, 0.02), 0.5)
    cafe = material("A_Cafe", (0.05, 0.025, 0.01), 0.6)
    ala = material("A_Ala", (0.75, 0.90, 1.0), 0.15)
    bola((0, 0.07, 0.30), (0.13, 0.17, 0.13), miel, "root")
    for y, r in ((0.05, 0.131), (0.14, 0.118), (0.205, 0.082)):
        curva("franja", [(r * math.cos(math.tau * i / 28), y, 0.30 + r * math.sin(math.tau * i / 28)) for i in range(28)],
              0.017, cafe, "root", cerrada=True)
    c, r = Vector((0, -0.13, 0.34)), Vector((0.135, 0.12, 0.125))
    bola(c, r, miel, "head")
    cara("A", c, r, 0.055, 0.36, 0.048, 0.295, cafe, cafe, 0.425)
    for s in (1, -1):
        curva("antena", [(0.045 * s, -0.15, 0.45), (0.07 * s, -0.17, 0.52), (0.11 * s, -0.19, 0.545)], 0.007, cafe, "head")
        bola((0.115 * s, -0.19, 0.55), (0.022, 0.022, 0.022), cafe, "head", None, 12, 8)
        lado = "L" if s > 0 else "R"
        bola((0.17 * s, 0.05, 0.45), (0.15, 0.085, 0.012), ala, "wing." + lado)
        bola((0.13 * s, 0.14, 0.43), (0.10, 0.065, 0.010), ala, "wing." + lado)
        for y in (0.0, 0.07, 0.14):
            capsula((0.06 * s, y, 0.20), (0.095 * s, y - 0.02, 0.13), 0.016, 0.012, cafe, "root", 10, 8)
    cerrar("Xoknaay", [("root", None, (0, 0, 0.3), (0, 0, 0.4)),
                       ("head", "root", (0, -0.08, 0.34), (0, -0.08, 0.46)),
                       ("wing.L", "root", (0.05, 0.05, 0.43), (0.3, 0.05, 0.47)),
                       ("wing.R", "root", (-0.05, 0.05, 0.43), (-0.3, 0.05, 0.47))])


# =============== abuela Ix Kaab ===============
def abuela():
    nuevo()
    piel = material("K_Piel", PIEL, 0.65)
    cana = material("K_Cana", (0.62, 0.62, 0.65), 0.5)
    blanco = material("K_Huipil", (0.85, 0.80, 0.68), 0.8)
    miel = material("K_Rebozo", (0.55, 0.20, 0.03), 0.8)
    verde = material("K_Verde", (0.03, 0.30, 0.17), 0.6)
    rojo = material("K_Rojo", (0.45, 0.03, 0.05), 0.7)
    labio = material("K_Labio", (0.32, 0.07, 0.06), 0.4)
    torno("huipil", [(0.07, 0.23, 0.19), (0.2, 0.205, 0.17), (0.38, 0.165, 0.14), (0.5, 0.155, 0.125),
                     (0.58, 0.145, 0.115), (0.64, 0.06, 0.055)], blanco, "spine")
    aro((0, 0, 0.12), 0.222, 0.183, 0.016, rojo, "spine")
    aro((0, 0, 0.16), 0.214, 0.176, 0.016, verde, "spine")
    torno("rebozo", [(0.44, 0.188, 0.155), (0.52, 0.19, 0.152), (0.60, 0.155, 0.122), (0.645, 0.075, 0.068)],
          miel, "spine", tapa=False)
    for s in (1, -1):
        capsula((0.045 * s, -0.150, 0.50), (0.06 * s, -0.175, 0.42), 0.030, 0.016, miel, "spine", 10, 8)
        capsula((0.07 * s, 0, 0.14), (0.075 * s, -0.01, 0.05), 0.035, 0.03, piel, "root")
        bola((0.078 * s, -0.035, 0.028), (0.052, 0.082, 0.028), material("K_Huarache", (0.2, 0.085, 0.025), 0.7), "root")
        h = "arm.L" if s > 0 else "arm.R"
        capsula((0.14 * s, 0, 0.55), (0.215 * s, -0.01, 0.44), 0.055, 0.046, miel, h)
        capsula((0.215 * s, -0.01, 0.44), (0.25 * s, -0.05, 0.34), 0.032, 0.027, piel, h)
        bola((0.26 * s, -0.058, 0.322), (0.040, 0.036, 0.042), piel, h)
    capsula((0, 0, 0.61), (0, 0, 0.68), 0.045, 0.045, piel, "spine")
    c, r = Vector((0, 0, 0.855)), Vector((0.215, 0.20, 0.205))
    bola(c, r, piel, "head", None, 48, 28)
    bola((0, 0.035, 0.905), (0.226, 0.205, 0.185), cana, "head", None, 40, 24)      # pelo
    bola((0, 0.13, 1.05), (0.095, 0.09, 0.085), cana, "head")                      # chongo
    aro((0, 0.115, 1.015), 0.075, 0.07, 0.014, rojo, "head")
    for s in (1, -1):
        bola((0.200 * s, -0.04, 0.85), (0.05, 0.07, 0.13), cana, "head")
        bola((0.222 * s, -0.045, 0.775), (0.020, 0.020, 0.020), material("K_Oro", (1, 0.72, 0.22), 0.25, 1.0), "head")
        p, n = frente(c, r, 0.125 * s, 0.80)
        bola(p - n * 0.004, (0.028, 0.007, 0.018), material("K_Rubor", (0.55, 0.15, 0.11), 0.7), "head", n.to_track_quat("Y", "Z"))
        for k, dz in enumerate((0.012, -0.012)):                                    # arruguitas de sonrisa
            p0, n0 = frente(c, r, 0.122 * s, 0.862 + dz)
            p1, n1 = frente(c, r, 0.150 * s, 0.862 + dz * 2.2)
            curva("arruga", [p0 + n0 * 0.002, p1 + n1 * 0.002], 0.003, labio, "head")
    p, n = frente(c, r, 0, 0.808)
    bola(p + n * 0.004, (0.028, 0.024, 0.024), piel, "head")
    cara("K", c, r, 0.072, 0.865, 0.044, 0.752, labio, cana, 0.935)
    cerrar("IxKaab", humanoide_huesos(0.55, 0.66, 0.14))


# =============== alux ===============
def alux():
    nuevo()
    piel = material("L_Piel", (0.36, 0.19, 0.10), 0.7)
    manta = material("L_Manta", (0.62, 0.54, 0.36), 0.85)
    verde = material("L_Verde", (0.05, 0.28, 0.07), 0.7)
    jipi = material("L_Palma", (0.70, 0.50, 0.17), 0.8)
    cafe = material("L_Cafe", (0.05, 0.025, 0.012), 0.6)
    torno("camisa", [(0.17, 0.125, 0.10), (0.30, 0.112, 0.092), (0.40, 0.105, 0.085), (0.45, 0.05, 0.045)], manta, "spine")
    aro((0, 0, 0.245), 0.122, 0.100, 0.018, verde, "spine")
    for s in (1, -1):
        capsula((0.055 * s, 0, 0.19), (0.06 * s, -0.01, 0.055), 0.036, 0.028, piel, "root")
        bola((0.065 * s, -0.04, 0.025), (0.048, 0.078, 0.025), piel, "root")
        h = "arm.L" if s > 0 else "arm.R"
        capsula((0.10 * s, 0, 0.39), (0.18 * s, -0.03, 0.25), 0.036, 0.024, piel, h)
        bola((0.19 * s, -0.035, 0.235), (0.032, 0.030, 0.034), piel, h)
    c, r = Vector((0, 0, 0.62)), Vector((0.20, 0.18, 0.185))
    bola(c, r, piel, "head", None, 40, 24)
    for s in (1, -1):
        capsula((0.17 * s, 0, 0.62), (0.31 * s, 0.02, 0.69), 0.06, 0.008, piel, "head")
    torno("ala", [(0.745, 0.27, 0.255), (0.765, 0.275, 0.26), (0.772, 0.17, 0.155)], jipi, "head")
    torno("copa", [(0.765, 0.16, 0.148), (0.84, 0.135, 0.125), (0.90, 0.075, 0.07), (0.915, 0.02, 0.02)], jipi, "head")
    aro((0, 0, 0.79), 0.156, 0.144, 0.014, verde, "head")
    p, n = frente(c, r, 0, 0.575)
    bola(p + n * 0.008, (0.034, 0.030, 0.028), piel, "head")
    cara("L", c, r, 0.072, 0.63, 0.048, 0.52, cafe, cafe, 0.695)
    cerrar("Alux", humanoide_huesos(0.39, 0.45, 0.10))


# =============== Don Chuy, el maquinista ===============
def chuy():
    nuevo()
    piel = material("C_Piel", (0.42, 0.19, 0.09), 0.65)
    uni = material("C_Uniforme", (0.012, 0.115, 0.085), 0.7)
    pant = material("C_Pantalon", (0.025, 0.028, 0.035), 0.75)
    crema = material("C_Camisa", (0.85, 0.80, 0.66), 0.7)
    oro = material("C_Oro", (1, 0.72, 0.22), 0.25, 1.0)
    pelo = material("C_Pelo", (0.03, 0.02, 0.016), 0.5)
    labio = material("C_Labio", (0.30, 0.07, 0.06), 0.4)
    torno("saco", [(0.38, 0.17, 0.125), (0.5, 0.165, 0.125), (0.68, 0.205, 0.14), (0.76, 0.175, 0.115), (0.80, 0.06, 0.05)], uni, "spine")
    capsula((0, -0.105, 0.74), (0, -0.128, 0.60), 0.045, 0.012, crema, "spine", 12, 8)
    capsula((0, -0.132, 0.72), (0, -0.150, 0.58), 0.014, 0.020, material("C_Corbata", (0.45, 0.03, 0.05), 0.6), "spine", 10, 8)
    for k, z in enumerate((0.54, 0.47)):
        bola((0, -0.130, z), (0.018, 0.012, 0.018), oro, "spine", None, 10, 6)
    bola((0.095, -0.128, 0.66), (0.028, 0.012, 0.018), oro, "spine", None, 10, 6)   # placa
    aro((0, 0, 0.40), 0.172, 0.128, 0.020, pelo, "spine")
    for s in (1, -1):
        capsula((0.078 * s, 0, 0.40), (0.088 * s, 0, 0.08), 0.068, 0.052, pant, "root")
        bola((0.092 * s, -0.04, 0.04), (0.066, 0.11, 0.042), pelo, "root")
        h = "arm.L" if s > 0 else "arm.R"
        capsula((0.19 * s, 0, 0.72), (0.285 * s, -0.01, 0.50), 0.062, 0.044, uni, h)
        aro((0.28 * s, -0.01, 0.515), 0.047, 0.047, 0.009, oro, h)
        bola((0.30 * s, -0.018, 0.462), (0.045, 0.040, 0.048), piel, h)
    capsula((0, 0, 0.77), (0, 0, 0.85), 0.055, 0.055, piel, "spine")
    c, r = Vector((0, 0, 1.015)), Vector((0.205, 0.19, 0.20))
    bola(c, r, piel, "head", None, 48, 28)
    bola((0, 0.03, 1.045), (0.213, 0.192, 0.18), pelo, "head", None, 40, 24)
    for s in (1, -1):
        bola((0.208 * s, 0, 0.995), (0.035, 0.03, 0.05), piel, "head")
        capsula((0.008 * s, -0.20, 0.945), (0.085 * s, -0.175, 0.915), 0.026, 0.008, pelo, "head", 12, 8)   # bigote
    torno("gorra", [(1.135, 0.205, 0.192), (1.19, 0.215, 0.200), (1.245, 0.19, 0.178), (1.265, 0.08, 0.075)], uni, "head")
    aro((0, 0, 1.15), 0.210, 0.197, 0.018, oro, "head")
    bola((0, -0.185, 1.135), (0.11, 0.085, 0.014), pelo, "head")                     # visera
    bola((0, -0.205, 1.195), (0.030, 0.012, 0.030), oro, "head", None, 10, 6)
    p, n = frente(c, r, 0, 0.975)
    bola(p + n * 0.006, (0.034, 0.030, 0.030), piel, "head")
    cara("C", c, r, 0.07, 1.035, 0.042, 0.895, labio, pelo, 1.092)
    cerrar("DonChuy", humanoide_huesos(0.72, 0.82, 0.19))


# =============== buho mensajero de Xibalba ===============
def buho():
    nuevo()
    pluma = material("B_Pluma", (0.035, 0.022, 0.065), 0.8)
    pecho = material("B_Pecho", (0.115, 0.085, 0.16), 0.85)
    ojo = material("B_Ojo", (1.0, 0.55, 0.05), 0.2)
    pupila = material("B_Pupila", (0.01, 0.006, 0.004), 0.1)
    pico = material("B_Pico", (0.55, 0.28, 0.03), 0.4)
    bola((0, 0, 0.30), (0.22, 0.19, 0.28), pluma, "root", None, 32, 20)
    bola((0, -0.075, 0.27), (0.155, 0.13, 0.20), pecho, "root")
    for k in range(3):
        for x in (-0.07, 0.0, 0.07):
            z = 0.34 - 0.08 * k
            p, n = frente((0, -0.075, 0.27), (0.155, 0.13, 0.20), x + (0.035 if k % 2 else 0), z)
            curva("v", [p + Vector((-0.022, -0.002, 0.018)), p + Vector((0, -0.006, -0.004)), p + Vector((0.022, -0.002, 0.018))],
                  0.006, pluma, "root")
    c, r = Vector((0, -0.01, 0.62)), Vector((0.21, 0.18, 0.17))
    bola(c, r, pluma, "head", None, 36, 22)
    for s in (1, -1):
        capsula((0.12 * s, 0, 0.73), (0.205 * s, 0.01, 0.88), 0.055, 0.006, pluma, "head")
        p, n = frente(c, r, 0.085 * s, 0.63)
        q = n.to_track_quat("-Y", "Z")
        bola(p + n * 0.000, (0.085, 0.030, 0.085), pecho, "head", q)
        bola(p + n * 0.020, (0.058, 0.026, 0.058), ojo, "head", q)
        bola(p + n * 0.042, (0.024, 0.012, 0.032), pupila, "head", q)
        capsula((0.052 * s, -0.185, 0.725), (0.17 * s, -0.12, 0.665), 0.020, 0.028, pluma, "head", 10, 8)   # ceno
        capsula((0.08 * s, -0.02, 0.07), (0.085 * s, -0.07, 0.012), 0.028, 0.018, pico, "root", 10, 8)
        h = "wing.L" if s > 0 else "wing.R"
        bola((0.245 * s, 0.02, 0.32), (0.055, 0.14, 0.22), pluma, h)
        for k in range(3):
            capsula((0.25 * s, 0.01 + 0.055 * k, 0.24), (0.29 * s, 0.05 + 0.075 * k, 0.04 + 0.02 * k), 0.040, 0.010, pluma, h, 10, 8)
    capsula((0, -0.185, 0.605), (0, -0.215, 0.535), 0.035, 0.004, pico, "head", 12, 8)
    for x in (-0.07, 0, 0.07):
        capsula((x, 0.13, 0.14), (x * 1.5, 0.29, 0.02), 0.045, 0.012, pluma, "root", 10, 8)
    cerrar("Buho", [("root", None, (0, 0, 0.3), (0, 0, 0.45)),
                    ("head", "root", (0, 0, 0.5), (0, 0, 0.75)),
                    ("wing.L", "root", (0.19, 0.02, 0.46), (0.27, 0.05, 0.15)),
                    ("wing.R", "root", (-0.19, 0.02, 0.46), (-0.27, 0.05, 0.15))])


for f in (abeja, abuela, alux, chuy, buho):
    f()
