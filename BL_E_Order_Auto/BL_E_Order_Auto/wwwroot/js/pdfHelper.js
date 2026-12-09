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

window.downloadFileFromBytes = (fileName, contentType, bytes) => {
    const blob = new Blob([new Uint8Array(bytes)], { type: contentType });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};