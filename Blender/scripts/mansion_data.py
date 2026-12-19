# Written with Claude: shared mansion layout data (rooms, floors, links, valuable slots) for the Blender build scripts.
import math

H = 3.96                 # floor-to-floor = 22 risers of 0.18
SLAB = 0.2               # upper floor slab spans z = H - SLAB .. H
EXT_T, INT_T = 0.3, 0.2
STEP_R, STEP_T = 0.18, 0.28
NSTEP = round(H / STEP_R)
GROUND_Z = -0.54         # garden level, three risers below the ground floor
DOOR_W, DOOR_H = 1.2, 2.5
GALLERY_Y = 3.0          # front edge of the upper gallery; the stairs land here

# ---------------------------------------------------------------- rooms: name -> (x0, y0, x1, y1, floor)
ROOMS = {
    "Hall": (-6, -10, 6, 6, 0), "Service": (-6, 6, 6, 10, 0),
    "Salon": (-20, -10, -12, 0, 0), "Parlor": (-12, -10, -6, 0, 0), "Library": (-20, 0, -12, 10, 0), "Billiard": (-12, 0, -6, 10, 0),
    "Dining": (12, -10, 20, 0, 0), "Lounge": (6, -10, 12, 0, 0), "Kitchen": (12, 0, 20, 10, 0), "Security": (6, 0, 12, 10, 0),
    "HallVoid": (-6, -10, 6, GALLERY_Y, 1), "Gallery": (-6, GALLERY_Y, 6, 6, 1), "Corridor": (-20, 6, 20, 10, 1),
    "MasterBedroom": (-20, -10, -12, 0, 1), "Dressing": (-12, -10, -6, 0, 1), "GuestWest": (-20, 0, -12, 6, 1), "Trophy": (-12, 0, -6, 6, 1),
    "Office": (12, -10, 20, 0, 1), "ArtRoom": (6, -10, 12, 0, 1), "GuestEast": (12, 0, 20, 6, 1), "Study": (6, 0, 12, 6, 1),
}
VOIDS = {"HallVoid"}
# turret bay (west) = front half of an octagon centred on the front wall
OCT_C, OCT_R = (-16.0, -10.0), 3.25
OCT_A, OCT_S = OCT_R * math.cos(math.pi / 8), OCT_R * math.sin(math.pi / 8)
def oct_v(k):  # vertex k of the full octagon (angles 22.5 + 45k degrees)
    a = math.pi / 8 + k * math.pi / 4
    return (OCT_C[0] + OCT_R * math.cos(a), OCT_C[1] + OCT_R * math.sin(a))
BAY = [(OCT_C[0] - OCT_A, -10.0), oct_v(4), oct_v(5), oct_v(6), oct_v(7), (OCT_C[0] + OCT_A, -10.0)]
EXTENSIONS = {  # floor area outside the main rectangle, by room (bounding boxes for lookups)
    "Hall": [(-5, -12, 5, -10)], "HallVoid": [(-5, -12, 5, -10)],
    "Salon": [(-19.1, -13.1, -12.9, -10)], "MasterBedroom": [(-19.1, -13.1, -12.9, -10)],
    "Dining": [(13, -12, 19, -10)], "Office": [(13, -12, 19, -10)],
}
LINKS = [("Hall", "Parlor"), ("Hall", "Lounge"), ("Hall", "Service"), ("Parlor", "Salon"), ("Salon", "Library"), ("Parlor", "Billiard"),
         ("Library", "Billiard"), ("Billiard", "Service"), ("Lounge", "Dining"), ("Dining", "Kitchen"), ("Lounge", "Security"),
         ("Security", "Kitchen"), ("Security", "Service"),
         ("Gallery", "Trophy"), ("Gallery", "Study"), ("Gallery", "Corridor"), ("MasterBedroom", "Dressing"), ("MasterBedroom", "GuestWest"),
         ("Dressing", "Trophy"), ("GuestWest", "Corridor"), ("Trophy", "Corridor"), ("GuestWest", "Trophy"),
         ("Office", "ArtRoom"), ("Office", "GuestEast"), ("ArtRoom", "Study"), ("GuestEast", "Corridor"), ("Study", "Corridor"), ("GuestEast", "Study")]
LINKSET = {frozenset(l) for l in LINKS}
VALUABLES = [("Salon", (-13.2, -0.8)), ("Library", (-16.0, 9.2)), ("Dining", (16.0, -11.3)), ("Billiard", (-11.3, 0.8)),
             ("MasterBedroom", (-19.2, -0.9)), ("Office", (19.25, -0.65)), ("ArtRoom", (9.0, -5.0)), ("Trophy", (-9.0, 3.0))]

