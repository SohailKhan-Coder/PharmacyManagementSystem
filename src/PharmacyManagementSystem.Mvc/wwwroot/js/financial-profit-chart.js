(function () {
    const canvas = document.getElementById('profitChart');
    const data = window.financialProfitChart || [];
    if (!canvas || !window.Chart || data.length === 0) {
        return;
    }

    new Chart(canvas, {
        type: 'line',
        data: {
            labels: data.map(point => point.label),
            datasets: [{
                label: 'Net Profit (Rs)',
                data: data.map(point => point.netProfit),
                borderColor: '#198754',
                backgroundColor: 'rgba(25, 135, 84, 0.15)',
                fill: true,
                tension: 0.25
            }]
        },
        options: {
            responsive: true,
            plugins: {
                legend: { display: false }
            },
            scales: {
                y: {
                    ticks: {
                        callback: value => `Rs ${Number(value).toLocaleString()}`
                    }
                }
            }
        }
    });
})();
