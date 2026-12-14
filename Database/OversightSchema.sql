CREATE TABLE IF NOT EXISTS `penyaluran` (
	`id_penyaluran` int NOT NULL AUTO_INCREMENT,
	`id_kampanye` int NOT NULL,
	`id_penerima` int NULL,
	`id_pengaju` int NOT NULL,
	`jumlah` decimal(15,2) NOT NULL,
	`tujuan` varchar(1000) NOT NULL,
	`status_persetujuan` varchar(30) NOT NULL DEFAULT 'Menunggu',
	`bukti_penyaluran` varchar(255) NULL,
	`status_verifikasi_bukti` varchar(30) NOT NULL DEFAULT 'BelumDiunggah',
	`diverifikasi_oleh` int NULL,
	`catatan_verifikasi_bukti` text NULL,
	`tanggal_diajukan` datetime NOT NULL,
	`tanggal_bukti_diunggah` datetime NULL,
	`tanggal_bukti_diverifikasi` datetime NULL,
	PRIMARY KEY (`id_penyaluran`),
	KEY `IX_penyaluran_id_kampanye` (`id_kampanye`),
	KEY `IX_penyaluran_id_penerima` (`id_penerima`),
	KEY `IX_penyaluran_id_pengaju` (`id_pengaju`),
	KEY `IX_penyaluran_diverifikasi_oleh` (`diverifikasi_oleh`),
	CONSTRAINT `FK_penyaluran_kampanye` FOREIGN KEY (`id_kampanye`) REFERENCES `kampanye` (`id_kampanye`) ON DELETE RESTRICT,
	CONSTRAINT `FK_penyaluran_penerima_donasi` FOREIGN KEY (`id_penerima`) REFERENCES `penerima_donasi` (`id_penerima`) ON DELETE RESTRICT,
	CONSTRAINT `FK_penyaluran_pengaju` FOREIGN KEY (`id_pengaju`) REFERENCES `pengguna` (`id_pengguna`) ON DELETE RESTRICT,
	CONSTRAINT `FK_penyaluran_verifikator` FOREIGN KEY (`diverifikasi_oleh`) REFERENCES `pengguna` (`id_pengguna`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `persetujuan_penyaluran` (
	`id_persetujuan` int NOT NULL AUTO_INCREMENT,
	`id_penyaluran` int NOT NULL,
	`id_admin` int NOT NULL,
	`status` varchar(30) NOT NULL,
	`catatan` varchar(1000) NULL,
	`tanggal_diproses` datetime NOT NULL,
	PRIMARY KEY (`id_persetujuan`),
	KEY `IX_persetujuan_penyaluran_id_penyaluran` (`id_penyaluran`),
	KEY `IX_persetujuan_penyaluran_id_admin` (`id_admin`),
	CONSTRAINT `FK_persetujuan_penyaluran_penyaluran` FOREIGN KEY (`id_penyaluran`) REFERENCES `penyaluran` (`id_penyaluran`) ON DELETE RESTRICT,
	CONSTRAINT `FK_persetujuan_penyaluran_admin` FOREIGN KEY (`id_admin`) REFERENCES `pengguna` (`id_pengguna`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `pengaduan_kampanye` (
	`id_pengaduan` int NOT NULL AUTO_INCREMENT,
	`id_kampanye` int NOT NULL,
	`id_pelapor` int NOT NULL,
	`isi_pengaduan` varchar(2000) NOT NULL,
	`status` varchar(30) NOT NULL DEFAULT 'Menunggu',
	`id_admin_penanganan` int NULL,
	`tindak_lanjut` varchar(2000) NULL,
	`tanggal_dibuat` datetime NOT NULL,
	`tanggal_ditindaklanjuti` datetime NULL,
	PRIMARY KEY (`id_pengaduan`),
	KEY `IX_pengaduan_kampanye_id_kampanye` (`id_kampanye`),
	KEY `IX_pengaduan_kampanye_id_pelapor` (`id_pelapor`),
	KEY `IX_pengaduan_kampanye_id_admin_penanganan` (`id_admin_penanganan`),
	CONSTRAINT `FK_pengaduan_kampanye_kampanye` FOREIGN KEY (`id_kampanye`) REFERENCES `kampanye` (`id_kampanye`) ON DELETE RESTRICT,
	CONSTRAINT `FK_pengaduan_kampanye_pelapor` FOREIGN KEY (`id_pelapor`) REFERENCES `pengguna` (`id_pengguna`) ON DELETE RESTRICT,
	CONSTRAINT `FK_pengaduan_kampanye_penanganan` FOREIGN KEY (`id_admin_penanganan`) REFERENCES `pengguna` (`id_pengguna`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

