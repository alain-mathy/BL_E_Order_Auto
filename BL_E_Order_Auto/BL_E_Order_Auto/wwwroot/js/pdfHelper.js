window.pdfHelper = {
    openPdfFromBytes: function (fileName, byteBase64) {
        const linkSource = `data:application/pdf;base64,${byteBase64}`;
        const pdfWindow = window.open("");
        if (pdfWindow) {
            pdfWindow.document.write(
                `<iframe width='100%' height='100%' style='border:none;' src='${linkSource}'></iframe>`
            );
            pdfWindow.document.title = fileName;
        }
    }
};