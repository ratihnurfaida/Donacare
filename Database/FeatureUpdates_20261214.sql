-- Jalankan satu kali pada database db_donasi_kampus.
-- Menambah informasi rekening/kontak organisasi dan lokasi bencana kampanye.
ALTER TABLE `organisasi`
    ADD COLUMN `nama_bank` varchar(100) NULL,
    ADD COLUMN `nomor_rekening` varchar(100) NULL,
    ADD COLUMN `nama_pemilik_rekening` varchar(100) NULL,
    ADD COLUMN `nomor_kontak` varchar(30) NULL,
    ADD COLUMN `alamat_organisasi` varchar(500) NULL;

ALTER TABLE `kampanye`
    ADD COLUMN `lokasi_bencana` varchar(255) NULL;
