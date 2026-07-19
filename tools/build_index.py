"""
BStation19.db'den, MapsApp'in hızlı sorgulayacağı kompakt yardımcı veritabanı üretir.

Orijinal DB'ye DOKUNMAZ (salt-okunur açılır). Yanına BStationIndex.db yazar.

Üretilen tablolar:
  hucre  : id -> (lat, lng, angle)     -- birincil join: HTS baz alanının lider ID'si
  adres  : normalize adres -> (lat,lng)-- yedek çözüm: ID bulunamazsa adresten
  sektor : (lat,lng,opr) -> angle+cnt  -- aday sektör konileri (azimut belirsizse)
  vekil  : ilçe-merkezi vekil noktalar -- gerçek kule değil, ayıklanmalı

Kullanım:  python tools/build_index.py [kaynak.db] [hedef.db]
"""
import sqlite3, sys, os, time

SRC = sys.argv[1] if len(sys.argv) > 1 else r"C:\UYAPGoruntuleyici\BStation19.db"
DST = sys.argv[2] if len(sys.argv) > 2 else r"C:\UYAPGoruntuleyici\BStationIndex.db"


def log(msg, t0=None):
    s = "  (%.1fs)" % (time.time() - t0) if t0 else ""
    print(msg + s, flush=True)


def main():
    if not os.path.exists(SRC):
        print("Kaynak bulunamadi:", SRC); return 1
    if os.path.exists(DST):
        os.remove(DST)

    con = sqlite3.connect(DST)
    con.execute("PRAGMA journal_mode=OFF")
    con.execute("PRAGMA synchronous=OFF")
    con.execute("ATTACH DATABASE ? AS src", (SRC,))

    # 1) hucre: ID -> koordinat + o hucrenin kendi azimutu
    # ORDER BY (ANGLE IS NULL): acisi dolu satirlar en sona -> REPLACE ile onlar kalir
    t = time.time()
    con.execute("CREATE TABLE hucre(id INTEGER PRIMARY KEY, lat REAL, lng REAL, angle INTEGER)")
    con.execute("""INSERT OR REPLACE INTO hucre(id,lat,lng,angle)
                   SELECT ID, ENLEM, BOYLAM, ANGLE FROM src.LIST
                   WHERE ID IS NOT NULL AND ENLEM > 0 AND BOYLAM > 0
                   ORDER BY (ANGLE IS NULL)""")
    n = con.execute("SELECT COUNT(*) FROM hucre").fetchone()[0]
    log("hucre: %d satir" % n, t)

    # 2) adres: normalize adres -> koordinat (nkoord=1 ise tekil/guvenilir)
    t = time.time()
    con.execute("CREATE TABLE adres(adr TEXT PRIMARY KEY, lat REAL, lng REAL, nkoord INTEGER)")
    con.execute("""INSERT OR REPLACE INTO adres(adr,lat,lng,nkoord)
                   SELECT UPPER(TRIM(ADRES)), MIN(ENLEM), MIN(BOYLAM),
                          COUNT(DISTINCT ENLEM||','||BOYLAM)
                   FROM src.LIST
                   WHERE ADRES IS NOT NULL AND TRIM(ADRES) <> '' AND ENLEM > 0 AND BOYLAM > 0
                   GROUP BY UPPER(TRIM(ADRES))""")
    n = con.execute("SELECT COUNT(*) FROM adres").fetchone()[0]
    amb = con.execute("SELECT COUNT(*) FROM adres WHERE nkoord > 1").fetchone()[0]
    log("adres: %d benzersiz (%d tanesi coklu koordinat)" % (n, amb), t)

    # 3) sektor: bir kulenin bilinen sektor yonleri (aday koniler icin)
    t = time.time()
    con.execute("CREATE TABLE sektor(lat REAL, lng REAL, opr TEXT, angle INTEGER, cnt INTEGER)")
    con.execute("""INSERT INTO sektor(lat,lng,opr,angle,cnt)
                   SELECT ENLEM, BOYLAM, TRIM(OPR), ANGLE, COUNT(*)
                   FROM src.LIST
                   WHERE ENLEM > 0 AND BOYLAM > 0 AND ANGLE IS NOT NULL
                   GROUP BY ENLEM, BOYLAM, TRIM(OPR), ANGLE""")
    con.execute("CREATE INDEX ix_sektor_coord ON sektor(lat, lng)")
    n = con.execute("SELECT COUNT(*) FROM sektor").fetchone()[0]
    log("sektor: %d benzersiz sektor" % n, t)

    # 4) vekil: ilce merkezine yigilmis sahte "kule"ler (>100 kayit + tek aci)
    t = time.time()
    con.execute("CREATE TABLE vekil(lat REAL, lng REAL, cnt INTEGER)")
    con.execute("""INSERT INTO vekil(lat,lng,cnt)
                   SELECT ENLEM, BOYLAM, COUNT(*) FROM src.LIST
                   WHERE ENLEM > 0 AND BOYLAM > 0 AND ANGLE IS NOT NULL
                   GROUP BY ENLEM, BOYLAM
                   HAVING COUNT(*) > 100 AND COUNT(DISTINCT ANGLE) = 1""")
    con.execute("CREATE INDEX ix_vekil_coord ON vekil(lat, lng)")
    n = con.execute("SELECT COUNT(*) FROM vekil").fetchone()[0]
    log("vekil: %d nokta" % n, t)

    con.commit()
    con.execute("DETACH DATABASE src")
    t = time.time()
    con.execute("VACUUM")
    log("VACUUM", t)
    con.close()
    print("\nTamam -> %s  (%.0f MB)" % (DST, os.path.getsize(DST) / 1048576))
    return 0


if __name__ == "__main__":
    sys.exit(main())
