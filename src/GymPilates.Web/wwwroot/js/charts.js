// Chart.js Interop wrapper for GymPilates
(function () {
    const instances = {};

    function destroyIfExists(canvasId) {
        if (instances[canvasId]) {
            instances[canvasId].destroy();
            delete instances[canvasId];
        }
    }

    function getCanvas(canvasId) {
        const el = document.getElementById(canvasId);
        if (!el || typeof Chart === "undefined") return null;
        return el;
    }

    window.gymCharts = {
        renderDoughnut: function (canvasId, labels, values, colors) {
            destroyIfExists(canvasId);
            const canvas = getCanvas(canvasId);
            if (!canvas) return;

            instances[canvasId] = new Chart(canvas, {
                type: "doughnut",
                data: {
                    labels: labels,
                    datasets: [{
                        data: values,
                        backgroundColor: colors,
                        borderWidth: 2,
                        borderColor: "#ffffff",
                        hoverOffset: 6
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    cutout: "66%",
                    plugins: {
                        legend: {
                            position: "bottom",
                            labels: {
                                padding: 16,
                                usePointStyle: true,
                                font: { family: "'Plus Jakarta Sans', sans-serif", size: 12 }
                            }
                        }
                    }
                }
            });
        },

        renderBar: function (canvasId, labels, values, datasetLabel, colorHex) {
            destroyIfExists(canvasId);
            const canvas = getCanvas(canvasId);
            if (!canvas) return;

            instances[canvasId] = new Chart(canvas, {
                type: "bar",
                data: {
                    labels: labels,
                    datasets: [{
                        label: datasetLabel,
                        data: values,
                        backgroundColor: colorHex || "#2D6A4F",
                        borderRadius: 8,
                        maxBarThickness: 42
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false }
                    },
                    scales: {
                        y: {
                            beginAtZero: true,
                            grid: { color: "rgba(31, 41, 55, 0.06)" }
                        },
                        x: {
                            grid: { display: false }
                        }
                    }
                }
            });
        },

        renderLine: function (canvasId, labels, values, datasetLabel, colorHex) {
            destroyIfExists(canvasId);
            const canvas = getCanvas(canvasId);
            if (!canvas) return;

            const color = colorHex || "#2D6A4F";
            instances[canvasId] = new Chart(canvas, {
                type: "line",
                data: {
                    labels: labels,
                    datasets: [{
                        label: datasetLabel,
                        data: values,
                        borderColor: color,
                        backgroundColor: "rgba(45, 106, 79, 0.14)",
                        fill: true,
                        tension: 0.35,
                        pointRadius: 4,
                        pointBackgroundColor: color
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false }
                    },
                    scales: {
                        y: {
                            beginAtZero: true,
                            ticks: { precision: 0 },
                            grid: { color: "rgba(31, 41, 55, 0.06)" }
                        },
                        x: {
                            grid: { display: false }
                        }
                    }
                }
            });
        },

        captureImage: function (canvasId) {
            const chart = instances[canvasId];
            if (!chart) return null;
            try {
                return chart.toBase64Image("image/png", 1);
            } catch {
                return null;
            }
        },

        destroy: function (canvasId) {
            destroyIfExists(canvasId);
        }
    };
})();
