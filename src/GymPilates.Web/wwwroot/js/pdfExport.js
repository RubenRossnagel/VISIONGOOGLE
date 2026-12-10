// jsPDF + autoTable client-side PDF export for GymPilates
(function () {
    function createDoc() {
        if (!window.jspdf || !window.jspdf.jsPDF) {
            alert("La librería de PDF todavía se está cargando. Intentá nuevamente en unos segundos.");
            return null;
        }
        return new window.jspdf.jsPDF({ orientation: "portrait", unit: "mm", format: "a4" });
    }

    function drawHeader(doc, titulo, subtitulo, generado) {
        doc.setFillColor(45, 106, 79);
        doc.rect(0, 0, 210, 28, "F");

        doc.setTextColor(255, 255, 255);
        doc.setFont("helvetica", "bold");
        doc.setFontSize(15);
        doc.text(titulo || "Informe", 14, 12);

        doc.setFont("helvetica", "normal");
        doc.setFontSize(9.5);
        doc.text(subtitulo || "", 14, 19);
        if (generado) {
            doc.setFontSize(8.5);
            doc.text("Emitido: " + generado, 14, 24.5);
        }

        doc.setTextColor(31, 41, 55);
        return 35;
    }

    function drawKpis(doc, kpis, startY) {
        if (!kpis || kpis.length === 0) return startY;
        const margin = 14;
        const gap = 4;
        const totalWidth = 210 - margin * 2;
        const cardW = (totalWidth - gap * (kpis.length - 1)) / kpis.length;
        const cardH = 18;

        kpis.forEach((k, idx) => {
            const x = margin + idx * (cardW + gap);
            doc.setFillColor(247, 245, 240);
            doc.setDrawColor(226, 222, 213);
            doc.roundedRect(x, startY, cardW, cardH, 2.5, 2.5, "FD");

            doc.setFont("helvetica", "normal");
            doc.setFontSize(8);
            doc.setTextColor(100, 116, 139);
            doc.text(String(k.label), x + 3, startY + 6.5);

            doc.setFont("helvetica", "bold");
            doc.setFontSize(12);
            doc.setTextColor(31, 41, 55);
            doc.text(String(k.value), x + 3, startY + 14);
        });

        return startY + cardH + 7;
    }

    window.gymPdf = {
        exportInformeMensual: function (data) {
            const doc = createDoc();
            if (!doc) return;

            let y = drawHeader(doc, data.titulo, data.subtitulo, data.generado);
            y = drawKpis(doc, data.kpis, y);

            if (data.chart1 || data.chart2) {
                const imgH = 48;
                if (data.chart1 && data.chart2) {
                    doc.addImage(data.chart1, "PNG", 14, y, 86, imgH);
                    doc.addImage(data.chart2, "PNG", 108, y, 88, imgH);
                } else if (data.chart1) {
                    doc.addImage(data.chart1, "PNG", 50, y, 110, imgH);
                }
                y += imgH + 7;
            }

            doc.setFont("helvetica", "bold");
            doc.setFontSize(11);
            doc.setTextColor(45, 106, 79);
            doc.text("Alumnos que pagaron en el período (" + data.pagaron.length + ")", 14, y);
            y += 3;

            doc.autoTable({
                startY: y,
                head: [["DNI", "Alumno", "Grupos", "Abonado", "Próx. Venc."]],
                body: data.pagaron.length ? data.pagaron : [["-", "Sin pagos registrados en el período", "-", "-", "-"]],
                headStyles: { fillColor: [45, 106, 79], textColor: 255, fontSize: 8.5 },
                styles: { fontSize: 8, cellPadding: 2.5 },
                alternateRowStyles: { fillColor: [250, 248, 245] }
            });

            y = doc.lastAutoTable.finalY + 9;
            if (y > 245) {
                doc.addPage();
                y = 20;
            }

            doc.setFont("helvetica", "bold");
            doc.setFontSize(11);
            doc.setTextColor(185, 68, 60);
            doc.text("Alumnos pendientes de pago (" + data.pendientes.length + ")", 14, y);
            y += 3;

            doc.autoTable({
                startY: y,
                head: [["DNI", "Alumno", "Grupos", "Adeudado Est.", "Estado"]],
                body: data.pendientes.length ? data.pendientes : [["-", "Todos los alumnos activos registraron pago", "-", "-", "-"]],
                headStyles: { fillColor: [185, 68, 60], textColor: 255, fontSize: 8.5 },
                styles: { fontSize: 8, cellPadding: 2.5 },
                alternateRowStyles: { fillColor: [253, 246, 245] }
            });

            doc.save(data.fileName || "informe-mensual.pdf");
        },

        exportInformeAsistencias: function (data) {
            const doc = createDoc();
            if (!doc) return;

            let y = drawHeader(doc, data.titulo, data.subtitulo, data.generado);
            y = drawKpis(doc, data.kpis, y);

            if (data.chart1) {
                doc.addImage(data.chart1, "PNG", 14, y, 182, 52);
                y += 58;
            }

            doc.setFont("helvetica", "bold");
            doc.setFontSize(11);
            doc.setTextColor(45, 106, 79);
            doc.text("Detalle de asistencias por alumno", 14, y);
            y += 3;

            doc.autoTable({
                startY: y,
                head: [["DNI", "Alumno", "Sucursal", "Habilitadas", "Denegadas", "Último Ingreso"]],
                body: data.filas.length ? data.filas : [["-", "Sin asistencias registradas en el período", "-", "-", "-", "-"]],
                headStyles: { fillColor: [45, 106, 79], textColor: 255, fontSize: 8.5 },
                styles: { fontSize: 8, cellPadding: 2.5 },
                alternateRowStyles: { fillColor: [250, 248, 245] }
            });

            doc.save(data.fileName || "informe-asistencias.pdf");
        },

        exportFichaAlumno: function (data) {
            const doc = createDoc();
            if (!doc) return;

            let y = drawHeader(doc, data.titulo, data.subtitulo, null);

            const isOk = data.alumno.habilitado;
            doc.setFillColor(isOk ? 232 : 253, isOk ? 245 : 237, isOk ? 238 : 237);
            doc.setDrawColor(isOk ? 45 : 200, isOk ? 106 : 90, isOk ? 79 : 83);
            doc.roundedRect(14, y, 182, 26, 3, 3, "FD");

            doc.setFont("helvetica", "bold");
            doc.setFontSize(13);
            doc.setTextColor(31, 41, 55);
            doc.text(data.alumno.nombre, 19, y + 8);

            doc.setFont("helvetica", "normal");
            doc.setFontSize(9.5);
            doc.text("DNI: " + data.alumno.dni + "   ·   Tel: " + data.alumno.telefono, 19, y + 14.5);

            doc.setFont("helvetica", "bold");
            doc.setFontSize(10);
            doc.setTextColor(isOk ? 45 : 185, isOk ? 106 : 68, isOk ? 79 : 60);
            doc.text(data.alumno.estado + " — " + data.alumno.detalle, 19, y + 21.5);

            y += 34;

            doc.setFont("helvetica", "bold");
            doc.setFontSize(11);
            doc.setTextColor(31, 41, 55);
            doc.text("Grupos y Horarios", 14, y);
            y += 3;

            doc.autoTable({
                startY: y,
                head: [["Grupo", "Días y Horario", "Cuota Mensual", "Estado"]],
                body: data.grupos.length ? data.grupos : [["Sin grupos asignados", "-", "-", "-"]],
                headStyles: { fillColor: [45, 106, 79], textColor: 255, fontSize: 8.5 },
                styles: { fontSize: 8.5, cellPadding: 2.5 }
            });

            y = doc.lastAutoTable.finalY + 9;
            doc.setFont("helvetica", "bold");
            doc.setFontSize(11);
            doc.text("Historial de Pagos", 14, y);
            y += 3;

            doc.autoTable({
                startY: y,
                head: [["Fecha Pago", "Grupo", "Monto", "Vencimiento", "Método"]],
                body: data.pagos.length ? data.pagos : [["Sin pagos registrados", "-", "-", "-", "-"]],
                headStyles: { fillColor: [82, 121, 111], textColor: 255, fontSize: 8.5 },
                styles: { fontSize: 8.5, cellPadding: 2.5 }
            });

            if (data.pie) {
                const finalY = doc.lastAutoTable.finalY + 10;
                doc.setFont("helvetica", "italic");
                doc.setFontSize(9);
                doc.setTextColor(100, 116, 139);
                doc.text(data.pie, 14, Math.min(finalY, 285));
            }

            doc.save(data.fileName || "ficha-alumno.pdf");
        }
    };
})();
