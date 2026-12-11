"""Personajes del capitulo 2 (Boca del Cerro y Tenosique): Remigio el lanchero, un tapir y el gigante Zipacna.
El guion no describe su aspecto: es propuesta. Uso: blender -b -P 08_capitulo2.py"""
import math, os, sys
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piezas
from piezas import *

piezas.DEST = os.path.join(BASE, "unity", "TemayinPalenque", "Assets", "Cap2", "Modelos")


def cara(nombre, c, r, ojo_x, ojo_z, tam, boca_z, labio, cejas, ceja_z, iris=(0.05, 0.02, 0.008)):
    ojos(c, r, ojo_x, ojo_z, tam, iris=iris, nombre=nombre)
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


# =============== Remigio, el lanchero del Usumacinta ===============
def lanchero():
    nuevo()
    piel = material("R_Piel", (0.38, 0.17, 0.08), 0.65)
    camisa = material("R_Camisa", (0.72, 0.68, 0.56), 0.8)
    chaleco = material("R_Chaleco", (0.85, 0.27, 0.03), 0.6)
    pant = material("R_Pantalon", (0.09, 0.17, 0.30), 0.75)
    paja = material("R_Paja", (0.72, 0.55, 0.24), 0.85)
    banda = material("R_Banda", (0.04, 0.25, 0.12), 0.6)
    pelo = material("R_Pelo", (0.03, 0.02, 0.016), 0.5)
    labio = material("R_Labio", (0.30, 0.07, 0.06), 0.4)
    sand = material("R_Sandalia", (0.25, 0.12, 0.04), 0.7)
    torno("camisa", [(0.40, 0.165, 0.125), (0.52, 0.16, 0.12), (0.68, 0.20, 0.135), (0.75, 0.17, 0.11), (0.79, 0.06, 0.05)], camisa, "spine")
    torno("chaleco", [(0.50, 0.172, 0.132), (0.62, 0.176, 0.13), (0.70, 0.205, 0.14), (0.745, 0.19, 0.125)], chaleco, "spine", tapa=False)
    aro((0, -0.005, 0.60), 0.176, 0.133, 0.012, banda, "spine")
    for s in (1, -1):
        capsula((0.075 * s, 0, 0.42), (0.085 * s, 0, 0.10), 0.066, 0.056, pant, "root")
        capsula((0.085 * s, 0, 0.12), (0.09 * s, 0, 0.06), 0.052, 0.050, piel, "root")
        bola((0.09 * s, -0.04, 0.025), (0.060, 0.10, 0.028), sand, "root")
        h = "arm.L" if s > 0 else "arm.R"
        capsula((0.19 * s, 0, 0.72), (0.275 * s, -0.01, 0.52), 0.055, 0.044, camisa, h)
        capsula((0.275 * s, -0.01, 0.52), (0.30 * s, -0.03, 0.43), 0.040, 0.036, piel, h)
        bola((0.31 * s, -0.04, 0.41), (0.045, 0.040, 0.048), piel, h)
    capsula((0, 0, 0.77), (0, 0, 0.85), 0.055, 0.055, piel, "spine")
    c, r = Vector((0, 0, 1.015)), Vector((0.205, 0.19, 0.20))
    bola(c, r, piel, "head", None, 48, 28)
    bola((0, 0.035, 1.05), (0.211, 0.19, 0.17), pelo, "head", None, 40, 24)
    for s in (1, -1):
        bola((0.208 * s, 0, 0.995), (0.035, 0.03, 0.05), piel, "head")
    # sombrero de palma de ala ancha
    torno("ala", [(1.125, 0.37, 0.35), (1.145, 0.375, 0.355), (1.155, 0.21, 0.195)], paja, "head")
    torno("copa", [(1.15, 0.20, 0.188), (1.24, 0.172, 0.16), (1.295, 0.10, 0.092), (1.31, 0.03, 0.03)], paja, "head")
    aro((0, 0, 1.18), 0.205, 0.192, 0.014, banda, "head")
    p, n = frente(c, r, 0, 0.975)
    bola(p + n * 0.006, (0.034, 0.030, 0.030), piel, "head")
    cara("R", c, r, 0.07, 1.035, 0.042, 0.895, labio, pelo, 1.092)
    cerrar("Remigio", humanoide_huesos(0.72, 0.82, 0.19))


# =============== tapir (danta) ===============
def tapir():
    nuevo()
    cuerpo = material("T_Cuerpo", (0.045, 0.034, 0.03), 0.8)
    cara_m = material("T_Cara", (0.22, 0.15, 0.10), 0.75)
    pale = material("T_Oreja", (0.80, 0.74, 0.62), 0.8)
    bola((0, 0.06, 0.52), (0.31, 0.58, 0.36), cuerpo, "root", None, 36, 22)
    bola((0, 0.55, 0.50), (0.26, 0.20, 0.27), cuerpo, "root", None, 24, 14)                  # anca
    capsula((0, -0.30, 0.52), (0, -0.52, 0.58), 0.19, 0.16, cuerpo, "root", 20, 12)          # cuello
    for sx in (1, -1):
        for y in (-0.30, 0.46):
            capsula((0.19 * sx, y, 0.34), (0.19 * sx, y - 0.01, 0.07), 0.095, 0.075, cuerpo, "root", 14, 10)
            bola((0.19 * sx, y - 0.03, 0.03), (0.095, 0.115, 0.045), cuerpo, "root", None, 16, 10)
    capsula((0, 0.85, 0.52), (0, 0.97, 0.46), 0.045, 0.02, cuerpo, "root", 10, 8)             # colita
    c, r = Vector((0, -0.62, 0.62)), Vector((0.17, 0.24, 0.19))
    bola(c, r, cara_m, "head", None, 32, 20)
    capsula((0, -0.78, 0.66), (0, -1.02, 0.54), 0.105, 0.075, cara_m, "head", 18, 12)         # trompa
    bola((0, -1.03, 0.53), (0.075, 0.07, 0.065), cara_m, "head", None, 14, 10)
    for sx in (1, -1):
        bola((0.095 * sx, -0.55, 0.80), (0.075, 0.035, 0.10), cuerpo, "head")                # orejas
        bola((0.095 * sx, -0.55, 0.88), (0.062, 0.030, 0.045), pale, "head")                 # punta clara
    ojos(c, r, 0.115, 0.68, 0.034, iris=(0.03, 0.02, 0.012), nombre="T")
    cerrar("Tapir", [("root", None, (0, 0, 0.45), (0, 0.2, 0.5)),
                     ("head", "root", (0, -0.45, 0.58), (0, -0.7, 0.62))])


# =============== Zipacna, el que carga montanas ===============
def zipacna():
    nuevo()
    piel = material("Z_Piel", (0.30, 0.17, 0.09), 0.75)
    roca = material("Z_Roca", (0.20, 0.17, 0.14), 0.9)
    tela = material("Z_Tela", (0.45, 0.07, 0.04), 0.8)
    jade = material("Z_Jade", (0.03, 0.40, 0.24), 0.5)
    pelo = material("Z_Pelo", (0.03, 0.02, 0.016), 0.5)
    labio = material("Z_Labio", (0.22, 0.05, 0.04), 0.5)
    torno("torso", [(0.38, 0.30, 0.22), (0.55, 0.37, 0.26), (0.80, 0.47, 0.31), (1.00, 0.40, 0.26), (1.07, 0.12, 0.10)], piel, "spine")
    torno("falda", [(0.22, 0.34, 0.27), (0.34, 0.33, 0.26), (0.50, 0.30, 0.23)], tela, "spine", tapa=False)
    aro((0, 0, 0.50), 0.31, 0.24, 0.035, jade, "spine")
    for s in (1, -1):
        capsula((0.16 * s, 0, 0.40), (0.17 * s, 0, 0.07), 0.14, 0.11, piel, "root")
        bola((0.17 * s, -0.07, 0.04), (0.13, 0.19, 0.06), roca, "root")
        h = "arm.L" if s > 0 else "arm.R"
        capsula((0.47 * s, 0, 0.92), (0.64 * s, -0.04, 0.60), 0.13, 0.10, piel, h)
        capsula((0.64 * s, -0.04, 0.60), (0.66 * s, -0.12, 0.30), 0.095, 0.085, piel, h)
        bola((0.67 * s, -0.14, 0.24), (0.11, 0.10, 0.12), piel, h)
        aro((0.655 * s, -0.10, 0.38), 0.10, 0.10, 0.02, jade, h)
    capsula((0, 0, 1.0), (0, 0, 1.14), 0.12, 0.12, piel, "spine")
    c, r = Vector((0, 0, 1.30)), Vector((0.25, 0.23, 0.25))
    bola(c, r, piel, "head", None, 48, 28)
    bola((0, 0.045, 1.35), (0.262, 0.235, 0.22), pelo, "head", None, 40, 24)
    bola((0, -0.17, 1.40), (0.23, 0.07, 0.05), roca, "head")                                  # ceja pesada
    p, n = frente(c, r, 0, 1.25)
    bola(p + n * 0.01, (0.06, 0.05, 0.05), piel, "head")
    for s in (1, -1):
        bola((0.25 * s, 0, 1.27), (0.045, 0.04, 0.06), piel, "head")
        bola((0.29 * s, 0, 1.26), (0.04, 0.04, 0.04), jade, "head")
    cara("Z", c, r, 0.09, 1.33, 0.05, 1.15, labio, pelo, 1.40)
    cerrar("Zipacna", humanoide_huesos(0.92, 1.12, 0.46))


for f in (lanchero, tapir, zipacna):
    f()
