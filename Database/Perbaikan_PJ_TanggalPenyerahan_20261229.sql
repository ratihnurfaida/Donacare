-- Jalankan SATU KALI pada database db_donasi_kampus (backup dahulu).
-- Kolom dibuat NULL agar data kampanye lama tidak berubah.
ALTER TABLE `kampanye`
    ADD COLUMN `pj_nama` varchar(100) NULL,
    ADD COLUMN `pj_jabatan` varchar(100) NULL,
    ADD COLUMN `pj_telepon` varchar(30) NULL,
    ADD COLUMN `pj_email` varchar(100) NULL,
    ADD COLUMN `tanggal_penyerahan` date NULL;
