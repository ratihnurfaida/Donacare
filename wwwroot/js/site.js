// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener("click", function (event) {
    const button = event.target.closest("[data-toggle-password]");
    if (!button) return;

    const input = document.getElementById(button.dataset.togglePassword);
    if (!input) return;

    const showPassword = input.type === "password";
    input.type = showPassword ? "text" : "password";
    button.textContent = showPassword ? "Sembunyikan" : "Lihat";
    button.setAttribute("aria-pressed", String(showPassword));
});

document.querySelectorAll("[data-rupiah-display]").forEach(function (displayInput) {
    const rawInput = document.getElementById(displayInput.dataset.rupiahDisplay);
    const form = displayInput.form;
    if (!rawInput) return;

    displayInput.addEventListener("input", function () {
        const digits = displayInput.value.replace(/\D/g, "");
        rawInput.value = digits;
        displayInput.value = digits ? new Intl.NumberFormat("id-ID").format(Number(digits)) : "";
    });

    if (form) {
        form.addEventListener("submit", function (event) {
            rawInput.value = displayInput.value.replace(/\D/g, "");
            if (!rawInput.value || Number(rawInput.value) <= 0) {
                event.preventDefault();
                displayInput.setCustomValidity("Masukkan nominal donasi lebih dari Rp 0.");
                displayInput.reportValidity();
            } else {
                displayInput.setCustomValidity("");
            }
        });
        displayInput.addEventListener("input", function () { displayInput.setCustomValidity(""); });
    }
});

(function initializeGooglePlaceAutocomplete() {
    const hosts = document.querySelectorAll("[data-google-place-host]");
    if (!hosts.length) return;

    function loadGoogleMaps(key) {
        if (window.google?.maps?.importLibrary) return Promise.resolve();
        if (window.donacareGoogleMapsPromise) return window.donacareGoogleMapsPromise;

        window.donacareGoogleMapsPromise = new Promise(function (resolve, reject) {
            const script = document.createElement("script");
            script.src = "https://maps.googleapis.com/maps/api/js?key="
                + encodeURIComponent(key)
                + "&v=weekly&libraries=places&loading=async";
            script.async = true;
            script.onerror = reject;
            script.onload = resolve;
            document.head.appendChild(script);
        });
        return window.donacareGoogleMapsPromise;
    }

    hosts.forEach(async function (host) {
        const key = host.dataset.apiKey;
        const input = document.getElementById(host.dataset.targetId);
        const preview = document.getElementById(host.dataset.previewId);
        const help = host.parentElement.querySelector("[data-place-help]");
        if (!key || !input) {
            if (help) help.textContent = "Saran Google Maps belum dikonfigurasi. Lokasi tetap bisa diisi manual.";
            return;
        }

        try {
            await loadGoogleMaps(key);
            const { PlaceAutocompleteElement } = await google.maps.importLibrary("places");
            const autocomplete = new PlaceAutocompleteElement();
            autocomplete.includedRegionCodes = ["id"];
            autocomplete.setAttribute("placeholder", host.dataset.placeholder || "Cari alamat di Google Maps");
            autocomplete.addEventListener("gmp-select", async function (event) {
                try {
                    const place = event.placePrediction.toPlace();
                    await place.fetchFields({ fields: ["formattedAddress"] });
                    const address = place.formattedAddress || event.placePrediction.text?.toString();
                    if (!address) return;
                    input.value = address;
                    if (preview) preview.textContent = "Lokasi dipilih: " + address;
                } catch {
                    if (help) help.textContent = "Alamat tidak berhasil dipilih. Kamu bisa mengisinya secara manual.";
                }
            });
            host.replaceChildren(autocomplete);
            input.hidden = true;
            if (preview && input.value) preview.textContent = "Lokasi tersimpan: " + input.value;
            if (help) help.textContent = "Mulai ketik, lalu pilih alamat dari saran Google Maps.";
        } catch {
            if (help) help.textContent = "Saran Google Maps tidak dapat dimuat. Lokasi tetap bisa diisi manual.";
        }
    });
})();
