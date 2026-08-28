/**
 * Add Medicine — barcode lookup for USB wedge scanners, camera scanning, and manual entry.
 * Lookup goes through MVC → Pharmacy Web API. Never auto-saves; pharmacist must click Save Medicine.
 */
(function () {
    'use strict';

    const DUPLICATE_SCAN_MS = 500;
    const configEl = document.getElementById('medicineCreateConfig');
    const lookupUrl = configEl?.dataset.lookupUrl ?? '';
    const antiForgeryToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';

    let lastScan = { barcode: '', at: 0 };
    let isProcessing = false;
    let codeReader = null;
    let cameraModal = null;

    document.addEventListener('DOMContentLoaded', init);

    function init() {
        if (!lookupUrl) {
            return;
        }

        bindBarcodeInput();
        bindCameraControls();
        focusBarcodeInput();
    }

    /** Shared entry point for USB scanner, manual entry, and camera detection. */
    window.processMedicineBarcode = async function processMedicineBarcode(rawBarcode) {
        const barcode = normalizeBarcode(rawBarcode);
        if (!barcode) {
            showLookupStatus('Enter a valid barcode.', 'warning');
            focusBarcodeInput();
            return;
        }

        if (isDuplicateScan(barcode)) {
            return;
        }

        if (isProcessing) {
            return;
        }

        isProcessing = true;
        setBarcodeBusy(true);
        recordScan(barcode);

        try {
            const result = await lookupBarcode(barcode);
            if (!result.success) {
                showLookupStatus(result.error || 'Unable to look up barcode.', 'danger');
                return;
            }

            setFormBarcode(result.barcode || barcode);

            if (result.found) {
                populateForm(result);
                showFoundStatus(result);
            } else {
                clearFormExceptBarcode(result.barcode || barcode);
                showLookupStatus(
                    'Barcode not registered. Enter medicine information manually.',
                    'warning',
                    'bi-exclamation-triangle'
                );
            }
        } catch {
            showLookupStatus('Unable to reach the server. Check your connection and try again.', 'danger');
        } finally {
            isProcessing = false;
            setBarcodeBusy(false);
            focusBarcodeInput();
        }
    };

    function bindBarcodeInput() {
        const input = document.getElementById('barcodeLookupInput');
        const searchBtn = document.getElementById('barcodeSearchBtn');
        if (!input) {
            return;
        }

        input.addEventListener('keydown', event => {
            if (event.key === 'Enter') {
                event.preventDefault();
                window.processMedicineBarcode(input.value);
            }
        });

        searchBtn?.addEventListener('click', event => {
            event.preventDefault();
            window.processMedicineBarcode(input.value);
        });
    }

    function bindCameraControls() {
        cameraModal = document.getElementById('cameraScannerModal');
        const openBtn = document.getElementById('cameraScanBtn');
        const closeBtn = document.getElementById('cameraCloseBtn');

        openBtn?.addEventListener('click', openCameraScanner);
        closeBtn?.addEventListener('click', closeCameraScanner);
        cameraModal?.addEventListener('hidden.bs.modal', stopCameraScanner);
    }

    async function lookupBarcode(barcode) {
        const body = new FormData();
        body.append('barcode', barcode);
        body.append('__RequestVerificationToken', antiForgeryToken);

        const response = await fetch(lookupUrl, {
            method: 'POST',
            body,
            credentials: 'same-origin'
        });

        if (!response.ok) {
            throw new Error('Lookup failed');
        }

        const data = await response.json();
        return {
            success: data.success === true,
            found: data.found === true,
            error: data.error,
            barcode: data.barcode,
            existingMedicineId: data.existingMedicineId,
            isActive: data.isActive === true,
            name: data.name,
            genericName: data.genericName,
            brandName: data.brandName,
            strength: data.strength,
            dosageForm: data.dosageForm,
            unit: data.unit,
            description: data.description,
            categoryId: data.categoryId,
            companyId: data.companyId,
            reorderLevel: data.reorderLevel
        };
    }

    function populateForm(result) {
        setValue('medicineName', result.name);
        setValue('medicineGenericName', result.genericName);
        setValue('medicineBrandName', result.brandName);
        setValue('medicineBarcode', result.barcode);
        setValue('medicineStrength', result.strength);
        setValue('medicineDosageForm', result.dosageForm);
        setValue('medicineUnit', result.unit);
        setValue('medicineDescription', result.description);
        setSelectValue('medicineCategoryId', result.categoryId);
        setSelectValue('medicineCompanyId', result.companyId);
        setValue('medicineReorderLevel', result.reorderLevel ?? 0);
        setChecked('medicineIsActive', result.isActive !== false);
    }

    function clearFormExceptBarcode(barcode) {
        setValue('medicineName', '');
        setValue('medicineGenericName', '');
        setValue('medicineBrandName', '');
        setFormBarcode(barcode);
        setValue('medicineStrength', '');
        setValue('medicineDosageForm', '');
        setValue('medicineUnit', '');
        setValue('medicineDescription', '');
        setSelectValue('medicineCategoryId', '');
        setSelectValue('medicineCompanyId', '');
        setValue('medicineReorderLevel', 0);
        setChecked('medicineIsActive', true);
    }

    function showFoundStatus(result) {
        const inactiveNote = result.isActive
            ? ''
            : ' This medicine is currently inactive.';
        const duplicateNote = result.existingMedicineId
            ? ' This barcode is already registered — saving will fail unless you change the barcode or edit the existing record.'
            : '';

        showLookupStatus(
            `Medicine found — verify the information before saving.${inactiveNote}${duplicateNote}`,
            result.isActive ? 'success' : 'warning',
            result.isActive ? 'bi-check-circle' : 'bi-exclamation-triangle'
        );
    }

    function showLookupStatus(message, type, iconClass) {
        const el = document.getElementById('barcodeLookupStatus');
        if (!el) {
            return;
        }

        const icon = iconClass || (type === 'success' ? 'bi-check-circle' : type === 'warning' ? 'bi-exclamation-triangle' : 'bi-x-circle');
        el.className = `alert alert-${type} py-2 mb-0`;
        el.innerHTML = `<i class="bi ${icon} me-2"></i>${escapeHtml(message)}`;
        el.classList.remove('d-none');
    }

    function setFormBarcode(barcode) {
        setValue('medicineBarcode', barcode);
        const lookupInput = document.getElementById('barcodeLookupInput');
        if (lookupInput) {
            lookupInput.value = barcode;
        }
    }

    function setValue(id, value) {
        const el = document.getElementById(id);
        if (!el) {
            return;
        }

        el.value = value ?? '';
    }

    function setSelectValue(id, value) {
        const el = document.getElementById(id);
        if (!el) {
            return;
        }

        el.value = value ? String(value) : '';
    }

    function setChecked(id, checked) {
        const el = document.getElementById(id);
        if (el) {
            el.checked = checked;
        }
    }

    function normalizeBarcode(value) {
        return (value ?? '').trim();
    }

    function isDuplicateScan(barcode) {
        const now = Date.now();
        return lastScan.barcode === barcode && now - lastScan.at < DUPLICATE_SCAN_MS;
    }

    function recordScan(barcode) {
        lastScan = { barcode, at: Date.now() };
    }

    async function openCameraScanner() {
        if (!cameraModal) {
            return;
        }

        if (!navigator.mediaDevices?.getUserMedia) {
            showLookupStatus('Camera scanning is not supported in this browser.', 'warning');
            return;
        }

        const statusEl = document.getElementById('cameraStatus');
        if (statusEl) {
            statusEl.textContent = 'Requesting camera permission...';
        }

        bootstrap.Modal.getOrCreateInstance(cameraModal).show();

        try {
            await startCameraScanner();
        } catch (error) {
            const message = mapCameraError(error);
            if (statusEl) {
                statusEl.textContent = message;
            }
            showLookupStatus(message, 'danger');
        }
    }

    function closeCameraScanner() {
        stopCameraScanner();
        bootstrap.Modal.getInstance(cameraModal)?.hide();
    }

    async function startCameraScanner() {
        if (typeof ZXing === 'undefined') {
            throw new Error('Barcode library failed to load.');
        }

        const video = document.getElementById('cameraPreview');
        const statusEl = document.getElementById('cameraStatus');
        if (!video) {
            throw new Error('Camera preview element missing.');
        }

        stopCameraScanner();

        const hints = new Map();
        hints.set(ZXing.DecodeHintType.POSSIBLE_FORMATS, [
            ZXing.BarcodeFormat.EAN_13,
            ZXing.BarcodeFormat.EAN_8,
            ZXing.BarcodeFormat.UPC_A,
            ZXing.BarcodeFormat.CODE_128
        ]);

        codeReader = new ZXing.BrowserMultiFormatReader(hints);

        if (statusEl) {
            statusEl.textContent = 'Point the camera at a barcode...';
        }

        await codeReader.decodeFromVideoDevice(undefined, video, (result, error) => {
            if (result) {
                const barcode = result.getText();
                stopCameraScanner();
                bootstrap.Modal.getInstance(cameraModal)?.hide();

                const input = document.getElementById('barcodeLookupInput');
                if (input) {
                    input.value = barcode;
                }

                window.processMedicineBarcode(barcode);
                return;
            }

            if (error && !(error instanceof ZXing.NotFoundException)) {
                console.debug('Camera scan:', error);
            }
        });
    }

    function stopCameraScanner() {
        if (codeReader) {
            codeReader.reset();
            codeReader = null;
        }

        const video = document.getElementById('cameraPreview');
        if (video) {
            video.srcObject = null;
        }
    }

    function mapCameraError(error) {
        const name = error?.name ?? '';
        if (name === 'NotAllowedError' || name === 'PermissionDeniedError') {
            return 'Camera permission denied. Allow camera access or use the USB scanner.';
        }
        if (name === 'NotFoundError' || name === 'DevicesNotFoundError') {
            return 'No camera found on this device.';
        }
        if (name === 'NotReadableError') {
            return 'Camera is unavailable or already in use.';
        }
        return error?.message || 'Unable to start camera scanner.';
    }

    function focusBarcodeInput() {
        const input = document.getElementById('barcodeLookupInput');
        if (input && !isModalOpen()) {
            input.focus();
            input.select();
        }
    }

    function setBarcodeBusy(busy) {
        const input = document.getElementById('barcodeLookupInput');
        const searchBtn = document.getElementById('barcodeSearchBtn');
        const cameraBtn = document.getElementById('cameraScanBtn');

        if (input) {
            input.classList.toggle('opacity-50', busy);
        }
        if (searchBtn) {
            searchBtn.disabled = busy;
        }
        if (cameraBtn) {
            cameraBtn.disabled = busy;
        }
    }

    function isModalOpen() {
        return cameraModal?.classList.contains('show') ?? false;
    }

    function escapeHtml(text) {
        return String(text)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }
})();
