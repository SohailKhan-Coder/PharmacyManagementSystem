(function () {
    'use strict';

    const root = document.getElementById('dashboardRoot');
    if (!root) {
        return;
    }

    const config = {
        refreshUrl: root.dataset.refreshUrl,
        chartsUrl: root.dataset.chartsUrl,
        canViewFinancials: root.dataset.canViewFinancials === 'true'
    };

    const state = {
        datePreset: 3,
        fromDate: null,
        toDate: null,
        loading: false,
        data: window.dashboardInitialData,
        chartsData: null
    };

    const charts = {
        trend: null,
        salesOverview: null,
        profit: null,
        payment: null,
        topMedicines: null,
        inventoryStatus: null,
        expiryAnalysis: null
    };

    const currencyFormatter = new Intl.NumberFormat('en-PK', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
    });

    const numberFormatter = new Intl.NumberFormat('en-PK');

    function formatCurrency(value) {
        return `Rs ${currencyFormatter.format(Number(value) || 0)}`;
    }

    function formatNumber(value) {
        return numberFormatter.format(Number(value) || 0);
    }

    function formatDate(value) {
        if (!value) {
            return '—';
        }

        const date = new Date(value);
        return Number.isNaN(date.getTime()) ? value : date.toLocaleString('en-PK', {
            day: '2-digit',
            month: 'short',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }

    function formatDateOnly(value) {
        if (!value) {
            return '—';
        }

        const date = new Date(`${value}T00:00:00`);
        return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString('en-PK', {
            day: '2-digit',
            month: 'short',
            year: 'numeric'
        });
    }

    function paymentStatusBadge(status) {
        const normalized = String(status || '');
        let cls = 'text-bg-secondary';
        if (normalized === 'Paid') {
            cls = 'text-bg-success';
        } else if (normalized === 'Refunded') {
            cls = 'text-bg-danger';
        } else if (normalized === 'PartiallyPaid') {
            cls = 'text-bg-warning';
        }

        const label = normalized.replace(/([a-z])([A-Z])/g, 'Rs 1 Rs 2');
        return `<span class="badge ${cls}">${label}</span>`;
    }

    function trendText(changePercent) {
        if (changePercent === null || changePercent === undefined) {
            return '<span class="dashboard-card-trend dashboard-card-trend-neutral">No prior period data</span>';
        }

        const value = Number(changePercent);
        if (value > 0) {
            return `<span class="dashboard-card-trend dashboard-card-trend-up"><i class="bi bi-arrow-up-short"></i>${value}% vs prior period</span>`;
        }

        if (value < 0) {
            return `<span class="dashboard-card-trend dashboard-card-trend-down"><i class="bi bi-arrow-down-short"></i>${Math.abs(value)}% vs prior period</span>`;
        }

        return '<span class="dashboard-card-trend dashboard-card-trend-neutral">Unchanged vs prior period</span>';
    }

    function buildSummaryQueryParams() {
        const params = new URLSearchParams({
            datePreset: String(state.datePreset),
            chartRange: '1',
            recentCount: '5',
            alertListLimit: '10',
            topMedicinesLimit: '10',
            expiringWithinDays: '30'
        });

        if (state.datePreset === 7 && state.fromDate && state.toDate) {
            params.set('fromDate', state.fromDate);
            params.set('toDate', state.toDate);
        }

        return params.toString();
    }

    function buildChartsQueryParams() {
        const params = new URLSearchParams({
            datePreset: String(state.datePreset),
            topMedicinesLimit: '10'
        });

        if (state.datePreset === 7 && state.fromDate && state.toDate) {
            params.set('from', state.fromDate);
            params.set('to', state.toDate);
        }

        return params.toString();
    }

    function setLoading(isLoading) {
        state.loading = isLoading;
        root.classList.toggle('dashboard-loading', isLoading);
        const refreshBtn = document.getElementById('dashboardRefreshBtn');
        if (refreshBtn) {
            refreshBtn.disabled = isLoading;
        }

        if (isLoading) {
            const container = document.getElementById('dashboardSummaryCards');
            if (container && container.children.length === 0) {
                container.innerHTML = Array.from({ length: 8 }).map(() => `
                    <div class="col-sm-6 col-xl-3">
                        <div class="dashboard-metric-card dashboard-skeleton-card">
                            <div class="dashboard-skeleton dashboard-skeleton-icon"></div>
                            <div class="flex-grow-1">
                                <div class="dashboard-skeleton dashboard-skeleton-line w-75 mb-2"></div>
                                <div class="dashboard-skeleton dashboard-skeleton-line w-50"></div>
                            </div>
                        </div>
                    </div>`).join('');
            }
        }
    }

    function showError(message) {
        const errorEl = document.getElementById('dashboardError');
        const messageEl = document.getElementById('dashboardErrorMessage');
        if (!errorEl || !messageEl) {
            return;
        }

        messageEl.textContent = message || 'Unable to load dashboard data.';
        errorEl.classList.remove('d-none');
    }

    function hideError() {
        document.getElementById('dashboardError')?.classList.add('d-none');
    }

    async function fetchJson(url) {
        const response = await fetch(url, { headers: { Accept: 'application/json' } });
        if (!response.ok) {
            let message = `Request failed (${response.status}).`;
            try {
                const payload = await response.json();
                if (payload?.message) {
                    message = payload.message;
                }
            } catch {
                // Ignore JSON parse erroRs
            }

            throw new Error(message);
        }

        return response.json();
    }

    async function loadDashboard() {
        setLoading(true);
        hideError();

        try {
            const [summary, charts] = await Promise.all([
                fetchJson(`${config.refreshUrl}?${buildSummaryQueryParams()}`),
                fetchJson(`${config.chartsUrl}?${buildChartsQueryParams()}`)
            ]);

            state.data = summary;
            state.chartsData = charts;
            renderDashboard(summary, charts);
        } catch (error) {
            console.error('Dashboard refresh failed', error);
            showError(error.message);

            if (!state.data) {
                renderSkeletonEmptyState();
            }
        } finally {
            setLoading(false);
        }
    }

    function renderSkeletonEmptyState() {
        document.getElementById('dashboardSummaryCards').innerHTML =
            '<div class="col-12"><div class="dashboard-card p-4 text-center text-muted">Unable to load dashboard data.</div></div>';
    }

    function renderDashboard(data, chartsData) {
        if (!data) {
            renderSkeletonEmptyState();
            return;
        }

        renderPeriodLabel(data);
        renderSummaryCards(data);
        renderLowStock(data);
        renderExpiryAlerts(data);
        renderRecentSales(data);
        renderRecentPurchases(data);
        renderChartsFromApi(chartsData || {}, data);
    }

    function renderPeriodLabel(data) {
        const label = document.getElementById('dashboardPeriodLabel');
        if (!label) {
            return;
        }

        label.textContent = `Showing data for ${formatDateOnly(data.periodFrom)} — ${formatDateOnly(data.periodTo)}`;
    }

    function summaryCard(icon, title, value, trendHtml, tone) {
        return `
            <div class="col-sm-6 col-xl-3">
                <div class="dashboard-metric-card dashboard-metric-${tone}">
                    <div class="dashboard-metric-icon"><i class="bi ${icon}"></i></div>
                    <div class="dashboard-metric-body">
                        <div class="dashboard-metric-label">${title}</div>
                        <div class="dashboard-metric-value">${value}</div>
                        ${trendHtml || ''}
                    </div>
                </div>
            </div>`;
    }

    function renderSummaryCards(data) {
        const container = document.getElementById('dashboardSummaryCards');
        if (!container) {
            return;
        }

        const showTodayTrend = data.datePreset === 0;
        const cards = [
            summaryCard(
                'bi-cash-stack',
                "Today's Sales",
                formatCurrency(data.todaySales),
                showTodayTrend ? trendText(data.periodSales?.changePercent) : '',
                'primary'),
            config.canViewFinancials
                ? summaryCard(
                    'bi-bag-check',
                    "Today's Purchases",
                    formatCurrency(data.todayPurchases),
                    showTodayTrend ? trendText(data.periodPurchases?.changePercent) : '',
                    'info')
                : '',
            config.canViewFinancials
                ? summaryCard(
                    'bi-graph-up-arrow',
                    "Today's Profit",
                    formatCurrency(data.todayProfit),
                    showTodayTrend ? trendText(data.periodProfit?.changePercent) : '',
                    'success')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-wallet', "Today's Payments", formatCurrency(data.todayPayments), '<span class="dashboard-card-trend dashboard-card-trend-neutral">POS + account payments</span>', 'primary')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-arrow-counterclockwise', "Today's Refunds", formatCurrency(data.todayRefunds), '', 'danger')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-box-seam', 'Inventory Value', formatCurrency(data.inventoryValue), '<span class="dashboard-card-trend dashboard-card-trend-neutral">Active batch cost value</span>', 'warning')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-wallet2', 'Customer Outstanding', formatCurrency(data.totalCustomerOutstanding), '<span class="dashboard-card-trend dashboard-card-trend-neutral">Ledger receivables</span>', 'danger')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-credit-card', 'Supplier Payable', formatCurrency(data.totalSupplierPayable), '<span class="dashboard-card-trend dashboard-card-trend-neutral">Ledger payables</span>', 'warning')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-cash-coin', "Today's Customer Payments", formatCurrency(data.todayCustomerPayments), '', 'success')
                : '',
            config.canViewFinancials
                ? summaryCard('bi-bank', "Today's Supplier Payments", formatCurrency(data.todaySupplierPayments), '', 'info')
                : '',
            summaryCard('bi-capsule', 'Total Medicines', formatNumber(data.totalMedicines), '', 'neutral'),
            summaryCard('bi-people', 'Total Customers', formatNumber(data.totalCustomers), '', 'neutral'),
            summaryCard('bi-truck', 'Total Suppliers', formatNumber(data.totalSuppliers), '', 'neutral'),
            summaryCard('bi-exclamation-triangle', 'Low Stock Items', formatNumber(data.lowStockCount), '<span class="dashboard-card-trend dashboard-card-trend-down">Requires attention</span>', 'danger')
        ].filter(Boolean);

        container.innerHTML = cards.join('');
    }

    function renderSalesOverviewMetrics(data) {
        const container = document.getElementById('salesOverviewMetrics');
        if (!container || !data.salesOverview) {
            return;
        }

        const overview = data.salesOverview;
        container.innerHTML = `
            <span class="dashboard-pill">Total: <strong>${formatCurrency(overview.totalSales)}</strong></span>
            <span class="dashboard-pill">Invoices: <strong>${formatNumber(overview.invoiceCount)}</strong></span>
            <span class="dashboard-pill">Avg: <strong>${formatCurrency(overview.averageInvoiceValue)}</strong></span>`;
    }

    function renderTopMedicines(data) {
        const tbody = document.getElementById('topMedicinesBody');
        if (!tbody) {
            return;
        }

        const items = data.topSellingMedicines || [];
        if (items.length === 0) {
            tbody.innerHTML = `<tr><td colspan="${config.canViewFinancials ? 4 : 3}" class="empty-state">No sales recorded for this period.</td></tr>`;
            return;
        }

        tbody.innerHTML = items.map(item => `
            <tr>
                <td>
                    <div class="fw-semibold">${escapeHtml(item.medicineName)}</div>
                    <div class="small text-muted">${escapeHtml(item.barcode || '')}</div>
                </td>
                <td class="text-end">${formatNumber(item.totalQuantitySold)}</td>
                <td class="text-end">${formatCurrency(item.totalRevenue)}</td>
                ${config.canViewFinancials ? `<td class="text-end">${formatCurrency(item.totalProfit)}</td>` : ''}
            </tr>`).join('');
    }

    function renderLowStock(data) {
        const tbody = document.getElementById('lowStockBody');
        if (!tbody) {
            return;
        }

        const items = data.lowStockMedicines || [];
        if (items.length === 0) {
            tbody.innerHTML = '<tr><td colspan="4" class="empty-state">No low-stock medicines.</td></tr>';
            return;
        }

        tbody.innerHTML = items.map(item => {
            const critical = item.totalRemainingQuantity <= 0;
            const statusClass = critical ? 'text-bg-danger' : 'text-bg-warning';
            const statusLabel = critical ? 'Critical' : 'Low';
            return `
                <tr>
                    <td>${escapeHtml(item.medicineName)}</td>
                    <td class="text-end">${formatNumber(item.totalRemainingQuantity)}</td>
                    <td class="text-end">${formatNumber(item.reorderLevel)}</td>
                    <td><span class="badge ${statusClass}">${statusLabel}</span></td>
                </tr>`;
        }).join('');
    }

    function renderExpiryTableRows(items, mode) {
        if (!items || items.length === 0) {
            const message = mode === 'expired'
                ? 'No expired medicines.'
                : 'No expiry alerts.';
            return `<tr><td colspan="4" class="empty-state">${message}</td></tr>`;
        }

        return items.map(item => {
            if (mode === 'expired') {
                return `
                    <tr>
                        <td>${escapeHtml(item.medicineName)}</td>
                        <td>${escapeHtml(item.batchNumber)}</td>
                        <td>${formatDateOnly(item.expiryDate)}</td>
                        <td class="text-end">${formatNumber(item.remainingQuantity)}</td>
                    </tr>`;
            }

            const days = item.daysUntilExpiry ?? 0;
            const badgeClass = days <= 30 ? 'text-bg-danger' : days <= 60 ? 'text-bg-warning' : 'text-bg-info';
            return `
                <tr>
                    <td>${escapeHtml(item.medicineName)}</td>
                    <td>${escapeHtml(item.batchNumber)}</td>
                    <td>${formatDateOnly(item.expiryDate)}</td>
                    <td class="text-end"><span class="badge ${badgeClass}">${formatNumber(days)}</span></td>
                </tr>`;
        }).join('');
    }

    function renderExpiryAlerts(data) {
        const alerts = data.expiryAlerts || {};
        document.getElementById('expiredCountBadge').textContent = formatNumber(alerts.expiredCount || data.expiredCount || 0);
        document.getElementById('expiry30CountBadge').textContent = formatNumber(alerts.expiringWithin30DaysCount || 0);
        document.getElementById('expiry60CountBadge').textContent = formatNumber(alerts.expiringWithin60DaysCount || 0);
        document.getElementById('expiry90CountBadge').textContent = formatNumber(alerts.expiringWithin90DaysCount || 0);

        document.getElementById('expiredBody').innerHTML = renderExpiryTableRows(alerts.expired || data.expiredMedicines, 'expired');
        document.getElementById('expiry30Body').innerHTML = renderExpiryTableRows(alerts.expiringWithin30Days, '30');
        document.getElementById('expiry60Body').innerHTML = renderExpiryTableRows(alerts.expiringWithin60Days, '60');
        document.getElementById('expiry90Body').innerHTML = renderExpiryTableRows(alerts.expiringWithin90Days, '90');
    }

    function renderRecentSales(data) {
        const tbody = document.getElementById('recentSalesBody');
        if (!tbody) {
            return;
        }

        const items = data.recentSales || [];
        if (items.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-state">No sales recorded for this period.</td></tr>';
            return;
        }

        tbody.innerHTML = items.map(item => `
            <tr>
                <td class="fw-semibold">${escapeHtml(item.invoiceNumber)}</td>
                <td>${escapeHtml(item.customerName || 'Walk-in')}</td>
                <td>${formatDate(item.saleDate)}</td>
                <td>${paymentStatusBadge(item.paymentStatus)}</td>
                <td class="text-end">${formatCurrency(item.totalAmount)}</td>
                <td class="text-end"><a href="/Sales/Details/${item.id}" class="btn btn-sm btn-link">View</a></td>
            </tr>`).join('');
    }

    function renderRecentPurchases(data) {
        const tbody = document.getElementById('recentPurchasesBody');
        if (!tbody) {
            return;
        }

        if (!config.canViewFinancials) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-state text-muted">Purchase details are restricted for your role.</td></tr>';
            return;
        }

        const items = data.recentPurchases || [];
        if (items.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-state">No purchases recorded for this period.</td></tr>';
            return;
        }

        tbody.innerHTML = items.map(item => `
            <tr>
                <td class="fw-semibold">${escapeHtml(item.invoiceNumber)}</td>
                <td>${escapeHtml(item.supplierName)}</td>
                <td>${formatDateOnly(item.purchaseDate)}</td>
                <td>${paymentStatusBadge(item.paymentStatus)}</td>
                <td class="text-end">${formatCurrency(item.totalAmount)}</td>
                <td class="text-end"><a href="/Purchases/Details/${item.id}" class="btn btn-sm btn-link">View</a></td>
            </tr>`).join('');
    }

    function renderPaymentSummary(data) {
        const stats = document.getElementById('paymentSummaryStats');
        if (!stats || !config.canViewFinancials) {
            return;
        }

        const summary = data.paymentSummary;
        if (!summary) {
            stats.innerHTML = '';
            return;
        }

        stats.innerHTML = `
            <div class="row g-2 small">
                <div class="col-6"><span class="text-muted">Paid</span><div class="fw-semibold">${formatCurrency(summary.paid)}</div></div>
                <div class="col-6"><span class="text-muted">Outstanding</span><div class="fw-semibold text-danger">${formatCurrency(summary.outstanding)}</div></div>
            </div>`;
    }

    function chartCurrencyTooltip(context) {
        const value = context.parsed.y ?? context.parsed;
        return `${context.dataset.label}: ${formatCurrency(value)}`;
    }

    function destroyChart(chart) {
        if (chart) {
            chart.destroy();
        }
    }

    function hasChartValues(points, keys) {
        return (points || []).some(point => keys.some(key => Number(point[key]) !== 0));
    }

    function renderSalesOverviewMetricsFromTrend(points) {
        const container = document.getElementById('salesOverviewMetrics');
        if (!container) {
            return;
        }

        const totalSales = (points || []).reduce((sum, point) => sum + Number(point.sales || 0), 0);
        const activeDays = (points || []).filter(point => Number(point.sales) > 0).length;
        const average = activeDays > 0 ? totalSales / activeDays : 0;

        container.innerHTML = `
            <span class="dashboard-pill">Total: <strong>${formatCurrency(totalSales)}</strong></span>
            <span class="dashboard-pill">Active Days: <strong>${formatNumber(activeDays)}</strong></span>
            <span class="dashboard-pill">Daily Avg: <strong>${formatCurrency(average)}</strong></span>`;
    }

    function renderChartsFromApi(chartsData, summaryData) {
        renderTrendChart(chartsData.salesVsPurchases || summaryData.trendChart || []);
        renderSalesOverviewMetricsFromTrend(chartsData.salesTrend || []);
        renderSalesOverviewChart(chartsData.salesTrend || summaryData.salesOverview?.dailySales || []);
        if (config.canViewFinancials) {
            renderProfitChart(chartsData.profitTrend || summaryData.profitAnalysis || []);
            renderPaymentChart(chartsData.paymentMethods || summaryData.paymentSummary);
        }

        renderTopMedicinesChart(chartsData.topMedicines || summaryData.topSellingMedicines || []);
        renderInventoryStatusChart(chartsData.inventoryStatus);
        renderExpiryAnalysisChart(chartsData.expiryAnalysis);
        renderPaymentSummary({ paymentSummary: chartsData.paymentMethods || summaryData.paymentSummary });
    }

    function renderCharts(data) {
        renderChartsFromApi({}, data);
    }

    function renderTrendChart(points) {
        const canvas = document.getElementById('trendChart');
        const empty = document.getElementById('trendChartEmpty');
        if (!canvas) {
            return;
        }

        const keys = config.canViewFinancials ? ['sales', 'purchases', 'profit'] : ['sales'];
        const hasData = hasChartValues(points, keys);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.trend);
        if (!hasData) {
            charts.trend = null;
            return;
        }

        const datasets = [
            {
                label: 'Sales',
                data: points.map(p => p.sales),
                borderColor: '#0f766e',
                backgroundColor: 'rgba(15, 118, 110, 0.12)',
                tension: 0.35,
                fill: true
            }
        ];

        if (config.canViewFinancials) {
            datasets.push(
                {
                    label: 'Purchases',
                    data: points.map(p => p.purchases),
                    borderColor: '#1d4ed8',
                    backgroundColor: 'rgba(29, 78, 216, 0.08)',
                    tension: 0.35
                },
                {
                    label: 'Profit',
                    data: points.map(p => p.profit),
                    borderColor: '#15803d',
                    backgroundColor: 'rgba(21, 128, 61, 0.08)',
                    tension: 0.35
                }
            );
        }

        charts.trend = new Chart(canvas, {
            type: 'line',
            data: {
                labels: points.map(p => p.label),
                datasets
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: { callbacks: { label: chartCurrencyTooltip } }
                },
                scales: {
                    y: {
                        ticks: {
                            callback: value => formatCurrency(value)
                        }
                    }
                }
            }
        });
    }

    function renderSalesOverviewChart(points) {
        const canvas = document.getElementById('salesOverviewChart');
        const empty = document.getElementById('salesOverviewEmpty');
        if (!canvas) {
            return;
        }

        const hasData = hasChartValues(points, ['sales']);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.salesOverview);
        if (!hasData) {
            charts.salesOverview = null;
            return;
        }

        charts.salesOverview = new Chart(canvas, {
            type: 'line',
            data: {
                labels: points.map(p => p.label),
                datasets: [{
                    label: 'Daily Sales',
                    data: points.map(p => p.sales),
                    borderColor: '#0f766e',
                    backgroundColor: 'rgba(15, 118, 110, 0.12)',
                    fill: true,
                    tension: 0.35
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: chartCurrencyTooltip } }
                },
                scales: {
                    y: {
                        ticks: { callback: value => formatCurrency(value) }
                    }
                }
            }
        });
    }

    function renderProfitChart(points) {
        const canvas = document.getElementById('profitChart');
        const empty = document.getElementById('profitChartEmpty');
        if (!canvas) {
            return;
        }

        const hasData = hasChartValues(points, ['profit']);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.profit);
        if (!hasData) {
            charts.profit = null;
            return;
        }

        charts.profit = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: points.map(p => p.label),
                datasets: [{
                    label: 'Daily Profit',
                    data: points.map(p => p.profit),
                    backgroundColor: 'rgba(21, 128, 61, 0.75)',
                    borderRadius: 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: chartCurrencyTooltip } }
                },
                scales: {
                    y: {
                        ticks: { callback: value => formatCurrency(value) }
                    }
                }
            }
        });
    }

    function renderTopMedicinesChart(items) {
        const canvas = document.getElementById('topMedicinesChart');
        const empty = document.getElementById('topMedicinesChartEmpty');
        if (!canvas) {
            return;
        }

        const hasData = (items || []).some(item => Number(item.totalQuantitySold) > 0);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.topMedicines);
        if (!hasData) {
            charts.topMedicines = null;
            return;
        }

        charts.topMedicines = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: items.map(item => item.medicineName),
                datasets: [
                    {
                        label: 'Quantity Sold',
                        data: items.map(item => item.totalQuantitySold),
                        backgroundColor: 'rgba(29, 78, 216, 0.75)',
                        yAxisID: 'y'
                    },
                    {
                        label: 'Revenue',
                        data: items.map(item => item.totalRevenue),
                        backgroundColor: 'rgba(15, 118, 110, 0.75)',
                        yAxisID: 'y1'
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: {
                        callbacks: {
                            label(context) {
                                if (context.dataset.label === 'Revenue') {
                                    return `${context.dataset.label}: ${formatCurrency(context.parsed.y)}`;
                                }

                                return `${context.dataset.label}: ${formatNumber(context.parsed.y)}`;
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        type: 'linear',
                        position: 'left',
                        ticks: { callback: value => formatNumber(value) }
                    },
                    y1: {
                        type: 'linear',
                        position: 'right',
                        grid: { drawOnChartArea: false },
                        ticks: { callback: value => formatCurrency(value) }
                    }
                }
            }
        });
    }

    function renderInventoryStatusChart(status) {
        const canvas = document.getElementById('inventoryStatusChart');
        const empty = document.getElementById('inventoryStatusChartEmpty');
        if (!canvas) {
            return;
        }

        const values = status
            ? [status.normalStock, status.lowStock, status.outOfStock, status.expiredBatches]
            : [];
        const hasData = values.some(value => Number(value) > 0);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.inventoryStatus);
        if (!hasData) {
            charts.inventoryStatus = null;
            return;
        }

        charts.inventoryStatus = new Chart(canvas, {
            type: 'doughnut',
            data: {
                labels: ['Normal Stock', 'Low Stock', 'Out of Stock', 'Expired Batches'],
                datasets: [{
                    data: values,
                    backgroundColor: ['#15803d', '#f59e0b', '#dc2626', '#64748b']
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: {
                        callbacks: {
                            label(context) {
                                return `${context.label}: ${formatNumber(context.parsed)}`;
                            }
                        }
                    }
                }
            }
        });
    }

    function renderExpiryAnalysisChart(analysis) {
        const canvas = document.getElementById('expiryAnalysisChart');
        const empty = document.getElementById('expiryAnalysisChartEmpty');
        if (!canvas) {
            return;
        }

        const values = analysis
            ? [
                analysis.expired,
                analysis.expiringWithin30Days,
                analysis.expiringWithin60Days,
                analysis.expiringWithin90Days
            ]
            : [];
        const hasData = values.some(value => Number(value) > 0);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.expiryAnalysis);
        if (!hasData) {
            charts.expiryAnalysis = null;
            return;
        }

        charts.expiryAnalysis = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: ['Expired', 'Within 30 Days', 'Within 60 Days', 'Within 90 Days'],
                datasets: [{
                    label: 'Batch Count',
                    data: values,
                    backgroundColor: ['#64748b', '#dc2626', '#f59e0b', '#1d4ed8'],
                    borderRadius: 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label(context) {
                                return `${formatNumber(context.parsed.y)} batches`;
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        ticks: { callback: value => formatNumber(value) }
                    }
                }
            }
        });
    }

    function renderPaymentChart(summary) {
        const canvas = document.getElementById('paymentChart');
        const empty = document.getElementById('paymentChartEmpty');
        if (!canvas) {
            return;
        }

        const values = summary
            ? [summary.cash, summary.card, summary.bankTransfer, summary.credit]
            : [];
        const hasData = values.some(value => Number(value) > 0);
        canvas.classList.toggle('d-none', !hasData);
        empty?.classList.toggle('d-none', hasData);

        destroyChart(charts.payment);
        if (!hasData) {
            charts.payment = null;
            return;
        }

        charts.payment = new Chart(canvas, {
            type: 'doughnut',
            data: {
                labels: ['Cash', 'Card', 'Bank Transfer', 'Credit'],
                datasets: [{
                    data: values,
                    backgroundColor: ['#0f766e', '#1d4ed8', '#7c3aed', '#f59e0b']
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: { callbacks: { label: chartCurrencyTooltip } }
                }
            }
        });
    }

    function escapeHtml(value) {
        return String(value ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function bindEvents() {
        document.getElementById('dashboardRefreshBtn')?.addEventListener('click', loadDashboard);
        document.getElementById('dashboardRetryBtn')?.addEventListener('click', loadDashboard);

        document.getElementById('dashboardDatePreset')?.addEventListener('change', event => {
            state.datePreset = Number(event.target.value);
            const customRange = document.getElementById('dashboardCustomRange');
            if (state.datePreset === 7) {
                customRange?.classList.remove('d-none');
                customRange?.classList.add('d-flex');
                return;
            }

            customRange?.classList.add('d-none');
            customRange?.classList.remove('d-flex');
            loadDashboard();
        });

        document.getElementById('dashboardApplyCustomRange')?.addEventListener('click', () => {
            state.fromDate = document.getElementById('dashboardFromDate')?.value || null;
            state.toDate = document.getElementById('dashboardToDate')?.value || null;
            if (!state.fromDate || !state.toDate) {
                showError('Please select both start and end dates for the custom range.');
                return;
            }

            loadDashboard();
        });
    }

    function init() {
        bindEvents();

        if (state.data?.datePreset !== undefined) {
            state.datePreset = state.data.datePreset;
            document.getElementById('dashboardDatePreset').value = String(state.datePreset);
        } else {
            document.getElementById('dashboardDatePreset').value = String(state.datePreset);
        }

        if (window.dashboardInitialError) {
            showError(window.dashboardInitialError);
            renderSkeletonEmptyState();
            return;
        }

        loadDashboard();
    }

    init();
})();
