/**
 * Pharmacy POS — unified barcode processing for USB wedge scanners and camera scanning.
 * Both paths call processBarcode(barcode) which uses the existing MVC LookupBarcode endpoint
 * (Medicine + Inventory API services). FEFO remains on the API at checkout.
 */
(function () {
    'use strict';

    const DUPLICATE_SCAN_MS = 500;
    const PAYMENT_METHOD = { Cash: 0, Card: 1, BankTransfer: 2, Credit: 3 };
    const configEl = document.getElementById('posConfig');
    const lookupUrl = configEl?.dataset.lookupUrl ?? '';
    const previewUrl = configEl?.dataset.previewUrl ?? '';
    const completeUrl = configEl?.dataset.completeUrl ?? '';
    const antiForgeryToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';

    let cart = [];
    let lastScan = { barcode: '', at: 0 };
    let isProcessing = false;
    let isPaymentSubmitting = false;
    let serverTotal = 0;
    let currentIdempotencyKey = null;
    let codeReader = null;
    let cameraModal = null;
    let paymentModal = null;

    document.addEventListener('DOMContentLoaded', init);

    function init() {
        cart = parseInitialCart();
        renderCart();
        bindBarcodeInput();
        bindCheckout();
        bindPaymentModal();
        bindCameraControls();
        focusBarcodeInput();
    }

    /** Shared entry point for USB scanner, manual entry, and camera detection. */
    window.processBarcode = async function processBarcode(rawBarcode) {
        const barcode = normalizeBarcode(rawBarcode);
        if (!barcode) {
            showAlert('Enter a valid barcode.', 'warning');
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
                showAlert(result.error || 'Unable to add medicine.', 'danger');
                return;
            }

            const added = addToCart(result);
            if (!added) {
                return;
            }

            clearBarcodeInput();
            showAlert(`Added ${result.medicineName} to cart.`, 'success', 2500);
        } catch {
            showAlert('Unable to reach the server. Check your connection and try again.', 'danger');
        } finally {
            isProcessing = false;
            setBarcodeBusy(false);
            focusBarcodeInput();
        }
    };

    function parseInitialCart() {
        const el = document.getElementById('posInitialCart');
        if (!el?.textContent) {
            return [];
        }

        try {
            return JSON.parse(el.textContent).map(line => ({
                medicineId: line.medicineId,
                medicineName: line.medicineName,
                barcode: line.barcode,
                availableStock: line.availableStock,
                quantity: line.quantity
            }));
        } catch {
            return [];
        }
    }

    function normalizeBarcode(value) {
        return (value ?? '').trim();
    }

    function isDuplicateScan(barcode) {
        const now = Date.now();
        if (lastScan.barcode === barcode && now - lastScan.at < DUPLICATE_SCAN_MS) {
            return true;
        }
        return false;
    }

    function recordScan(barcode) {
        lastScan = { barcode, at: Date.now() };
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
            error: data.error,
            medicineId: data.medicineId,
            medicineName: data.medicineName,
            barcode: data.barcode,
            availableStock: data.availableStock
        };
    }

    function addToCart(item) {
        const existing = cart.find(line => line.medicineId === item.medicineId);
        if (existing) {
            existing.availableStock = item.availableStock;
            if (existing.quantity >= existing.availableStock) {
                showAlert(`Cannot add more ${existing.medicineName} — only ${existing.availableStock} in stock.`, 'warning');
                return false;
            }
            existing.quantity += 1;
        } else {
            cart.push({
                medicineId: item.medicineId,
                medicineName: item.medicineName,
                barcode: item.barcode,
                availableStock: item.availableStock,
                quantity: 1
            });
        }

        renderCart();
        return true;
    }

    function renderCart() {
        const tbody = document.getElementById('posCartBody');
        const checkoutBtn = document.getElementById('posCheckoutBtn');
        if (!tbody) {
            return;
        }

        tbody.innerHTML = '';

        if (cart.length === 0) {
            tbody.innerHTML = '<tr><td colspan="4"><div class="empty-state"><i class="bi bi-cart"></i>Cart is empty — scan a barcode to begin.</div></td></tr>';
            if (checkoutBtn) {
                checkoutBtn.disabled = true;
            }
            return;
        }

        cart.forEach((line, index) => {
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>${escapeHtml(line.medicineName)}</td>
                <td class="text-muted">${escapeHtml(line.barcode)}</td>
                <td class="text-end">${line.availableStock}</td>
                <td class="text-end" style="max-width:120px">
                    <input type="number" min="1" max="${line.availableStock}" value="${line.quantity}"
                           class="form-control form-control-sm text-end pos-qty-input" data-index="${index}" />
                </td>`;
            tbody.appendChild(tr);
        });

        tbody.querySelectorAll('.pos-qty-input').forEach(input => {
            input.addEventListener('change', onQuantityChanged);
        });

        if (checkoutBtn) {
            checkoutBtn.disabled = false;
        }
    }

    function onQuantityChanged(event) {
        const index = Number(event.target.dataset.index);
        const line = cart[index];
        if (!line) {
            return;
        }

        let qty = parseInt(event.target.value, 10);
        if (Number.isNaN(qty) || qty < 1) {
            qty = 1;
        }
        if (qty > line.availableStock) {
            qty = line.availableStock;
            showAlert(`Maximum available quantity is ${line.availableStock}.`, 'warning', 3000);
        }

        line.quantity = qty;
        event.target.value = qty;
    }

    function bindBarcodeInput() {
        const input = document.getElementById('barcodeInput');
        const addBtn = document.getElementById('barcodeAddBtn');
        if (!input) {
            return;
        }

        input.addEventListener('keydown', event => {
            if (event.key === 'Enter') {
                event.preventDefault();
                window.processBarcode(input.value);
            }
        });

        addBtn?.addEventListener('click', event => {
            event.preventDefault();
            window.processBarcode(input.value);
        });
    }

    function bindCheckout() {
        document.getElementById('posCheckoutBtn')?.addEventListener('click', openPaymentFlow);
    }

    async function openPaymentFlow() {
        if (cart.length === 0) {
            showAlert('Add at least one medicine before checkout.', 'warning');
            return;
        }

        const customerId = document.getElementById('posCustomerId')?.value ?? '';
        if (!customerId) {
            showAlert('Select a customer before checkout.', 'warning');
            return;
        }

        const checkoutBtn = document.getElementById('posCheckoutBtn');
        if (checkoutBtn) {
            checkoutBtn.disabled = true;
        }

        try {
            const preview = await previewTotal();
            if (!preview.success) {
                showAlert(preview.error || 'Unable to calculate sale total.', 'danger');
                return;
            }

            serverTotal = preview.totalAmount;
            showPaymentModal(preview);
        } catch {
            showAlert('Unable to reach the server. Check your connection and try again.', 'danger');
        } finally {
            if (checkoutBtn) {
                checkoutBtn.disabled = cart.length === 0;
            }
        }
    }

    async function previewTotal() {
        const response = await fetch(previewUrl, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                RequestVerificationToken: antiForgeryToken
            },
            body: JSON.stringify(buildSalePayload()),
            credentials: 'same-origin'
        });

        if (!response.ok) {
            throw new Error('Preview failed');
        }

        const data = await response.json();
        return {
            success: data.success === true,
            error: data.error,
            subTotal: Number(data.subTotal ?? 0),
            discount: Number(data.discount ?? 0),
            tax: Number(data.tax ?? 0),
            totalAmount: Number(data.totalAmount ?? 0)
        };
    }

    function buildSalePayload() {
        return {
            customerId: document.getElementById('posCustomerId')?.value ?? '',
            discount: parseDecimal(document.getElementById('posDiscount')?.value),
            tax: parseDecimal(document.getElementById('posTax')?.value),
            lines: cart.map(line => ({
                medicineId: line.medicineId,
                medicineName: line.medicineName,
                barcode: line.barcode,
                availableStock: line.availableStock,
                quantity: line.quantity
            }))
        };
    }

    function bindPaymentModal() {
        paymentModal = document.getElementById('paymentModal');
        const methodSelect = document.getElementById('payMethod');
        const amountInput = document.getElementById('payAmountReceived');

        methodSelect?.addEventListener('change', onPaymentMethodChanged);
        amountInput?.addEventListener('input', updatePaymentPreview);
        document.getElementById('payReference')?.addEventListener('input', updatePaymentPreview);
        document.getElementById('paymentCompleteBtn')?.addEventListener('click', completePayment);
        paymentModal?.addEventListener('hidden.bs.modal', resetPaymentModal);
    }

    function showPaymentModal(preview) {
        hidePaymentError();
        currentIdempotencyKey = crypto.randomUUID();

        document.getElementById('paySubTotal').textContent = formatMoney(preview.subTotal);
        document.getElementById('payDiscount').textContent = formatMoney(preview.discount);
        document.getElementById('payTax').textContent = formatMoney(preview.tax);
        document.getElementById('payTotal').textContent = formatMoney(preview.totalAmount);

        const methodSelect = document.getElementById('payMethod');
        if (methodSelect) {
            methodSelect.value = String(PAYMENT_METHOD.Cash);
        }

        const amountInput = document.getElementById('payAmountReceived');
        if (amountInput) {
            amountInput.value = preview.totalAmount.toFixed(2);
        }

        document.getElementById('payReference').value = '';
        onPaymentMethodChanged();
        bootstrap.Modal.getOrCreateInstance(paymentModal).show();
    }

    function onPaymentMethodChanged() {
        const method = Number(document.getElementById('payMethod')?.value ?? PAYMENT_METHOD.Cash);
        const referenceRow = document.getElementById('payReferenceRow');
        const changeRow = document.getElementById('payChangeRow');
        const amountInput = document.getElementById('payAmountReceived');

        const needsReference = method === PAYMENT_METHOD.Card || method === PAYMENT_METHOD.BankTransfer;
        referenceRow?.classList.toggle('d-none', !needsReference);

        const isCash = method === PAYMENT_METHOD.Cash;
        changeRow?.classList.toggle('d-none', !isCash);

        if (method === PAYMENT_METHOD.Credit && amountInput) {
            amountInput.value = '0.00';
        } else if ((method === PAYMENT_METHOD.Card || method === PAYMENT_METHOD.BankTransfer) && amountInput) {
            amountInput.value = serverTotal.toFixed(2);
        }

        updatePaymentPreview();
    }

    function updatePaymentPreview() {
        const method = Number(document.getElementById('payMethod')?.value ?? PAYMENT_METHOD.Cash);
        const received = parseDecimal(document.getElementById('payAmountReceived')?.value);
        const changeEl = document.getElementById('payChange');
        const statusEl = document.getElementById('payStatusPreview');

        if (method === PAYMENT_METHOD.Cash && changeEl) {
            const change = Math.max(0, received - serverTotal);
            changeEl.textContent = formatMoney(change);
        }

        if (statusEl) {
            statusEl.textContent = predictPaymentStatus(method, received);
            statusEl.className = 'form-control form-control-lg bg-light fw-semibold ' + statusClass(method, received);
        }
    }

    function predictPaymentStatus(method, received) {
        if (received < 0) {
            return 'Invalid';
        }

        if (method === PAYMENT_METHOD.Cash) {
            return received >= serverTotal ? 'Paid' : 'Insufficient';
        }

        if (method === PAYMENT_METHOD.Card || method === PAYMENT_METHOD.BankTransfer) {
            const reference = document.getElementById('payReference')?.value?.trim() ?? '';
            if (!reference) {
                return 'Reference Required';
            }
            return received === serverTotal ? 'Paid' : 'Invalid Amount';
        }

        if (method === PAYMENT_METHOD.Credit) {
            if (received > serverTotal) {
                return 'Invalid';
            }
            if (received === serverTotal) {
                return 'Paid';
            }
            if (received > 0) {
                return 'Partially Paid';
            }
            return 'Unpaid';
        }

        return '—';
    }

    function statusClass(method, received) {
        const status = predictPaymentStatus(method, received);
        if (status === 'Paid') {
            return 'text-success';
        }
        if (status === 'Partially Paid' || status === 'Unpaid') {
            return 'text-warning';
        }
        return 'text-danger';
    }

    async function completePayment() {
        if (isPaymentSubmitting) {
            return;
        }

        hidePaymentError();

        const method = Number(document.getElementById('payMethod')?.value ?? PAYMENT_METHOD.Cash);
        const amountReceived = parseDecimal(document.getElementById('payAmountReceived')?.value);
        const transactionReference = document.getElementById('payReference')?.value?.trim() ?? '';

        if (amountReceived < 0) {
            showPaymentError('Payment amount cannot be negative.');
            return;
        }

        if ((method === PAYMENT_METHOD.Card || method === PAYMENT_METHOD.BankTransfer) && !transactionReference) {
            showPaymentError('Transaction reference is required for this payment method.');
            return;
        }

        isPaymentSubmitting = true;
        setPaymentBusy(true);

        try {
            const payload = {
                ...buildSalePayload(),
                invoiceNumber: document.getElementById('posInvoiceNumber')?.value?.trim() ?? '',
                notes: document.getElementById('posNotes')?.value?.trim() ?? '',
                paymentMethod: method,
                amountReceived,
                transactionReference: transactionReference || null,
                idempotencyKey: currentIdempotencyKey
            };

            const response = await fetch(completeUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    RequestVerificationToken: antiForgeryToken
                },
                body: JSON.stringify(payload),
                credentials: 'same-origin'
            });

            if (!response.ok) {
                throw new Error('Complete sale failed');
            }

            const data = await response.json();
            if (!data.success) {
                showPaymentError(data.error || 'Payment verification failed.');
                return;
            }

            bootstrap.Modal.getInstance(paymentModal)?.hide();
            window.location.href = data.redirectUrl;
        } catch {
            showPaymentError('Unable to complete the sale. Check your connection and try again.');
        } finally {
            isPaymentSubmitting = false;
            setPaymentBusy(false);
        }
    }

    function resetPaymentModal() {
        hidePaymentError();
        currentIdempotencyKey = null;
        isPaymentSubmitting = false;
        setPaymentBusy(false);
        focusBarcodeInput();
    }

    function setPaymentBusy(busy) {
        const btn = document.getElementById('paymentCompleteBtn');
        if (btn) {
            btn.disabled = busy;
            btn.innerHTML = busy
                ? '<span class="spinner-border spinner-border-sm me-1"></span>Processing...'
                : '<i class="bi bi-check-circle me-1"></i>Complete Payment';
        }
    }

    function showPaymentError(message) {
        const el = document.getElementById('paymentError');
        if (!el) {
            return;
        }
        el.textContent = message;
        el.classList.remove('d-none');
    }

    function hidePaymentError() {
        const el = document.getElementById('paymentError');
        if (!el) {
            return;
        }
        el.textContent = '';
        el.classList.add('d-none');
    }

    function parseDecimal(value) {
        const num = Number(value);
        return Number.isFinite(num) ? num : 0;
    }

    function formatMoney(value) {
        return 'Rs ' + Number(value).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function bindCameraControls() {
        cameraModal = document.getElementById('cameraScannerModal');
        const openBtn = document.getElementById('cameraScanBtn');
        const closeBtn = document.getElementById('cameraCloseBtn');

        openBtn?.addEventListener('click', openCameraScanner);
        closeBtn?.addEventListener('click', closeCameraScanner);

        cameraModal?.addEventListener('hidden.bs.modal', stopCameraScanner);
    }

    async function openCameraScanner() {
        if (!cameraModal) {
            return;
        }

        if (!navigator.mediaDevices?.getUserMedia) {
            showAlert('Camera scanning is not supported in this browser.', 'warning');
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
            showAlert(message, 'danger');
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

                const input = document.getElementById('barcodeInput');
                if (input) {
                    input.value = barcode;
                }

                window.processBarcode(barcode);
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
        const input = document.getElementById('barcodeInput');
        if (input && !isModalOpen()) {
            input.focus();
            input.select();
        }
    }

    function clearBarcodeInput() {
        const input = document.getElementById('barcodeInput');
        if (input) {
            input.value = '';
        }
    }

    function setBarcodeBusy(busy) {
        const input = document.getElementById('barcodeInput');
        const addBtn = document.getElementById('barcodeAddBtn');
        if (input) {
            input.classList.toggle('opacity-50', busy);
        }
        if (addBtn) {
            addBtn.disabled = busy;
        }
    }

    function isModalOpen() {
        return (cameraModal?.classList.contains('show') ?? false)
            || (paymentModal?.classList.contains('show') ?? false);
    }

    function showAlert(message, type, autoHideMs) {
        const container = document.getElementById('posAlerts');
        if (!container) {
            return;
        }

        const alert = document.createElement('div');
        alert.className = `alert alert-${type} alert-dismissible fade show mb-2`;
        alert.setAttribute('role', 'alert');
        alert.innerHTML = `${escapeHtml(message)}<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>`;
        container.appendChild(alert);

        if (autoHideMs) {
            setTimeout(() => bootstrap.Alert.getOrCreateInstance(alert).close(), autoHideMs);
        }
    }

    function escapeHtml(text) {
        return String(text)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function escapeAttr(text) {
        return escapeHtml(text).replace(/'/g, '&#39;');
    }
})();
