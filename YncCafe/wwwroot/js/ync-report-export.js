(() => {
    const download = document.getElementById("downloadRange");
    document.getElementById("printRange").addEventListener("click", () => window.print());
    download.addEventListener("click", () => {
        const lines = ["Date,Gross_MMK,Refunds_MMK,Net_MMK"];
        for (const row of document.querySelectorAll("#dailyExport [data-row]"))
            lines.push(row.dataset.row);
        const url = URL.createObjectURL(new Blob(["\uFEFF", lines.join("\r\n"), "\r\n"],
            {type:"text/csv;charset=utf-8"}));
        const a = document.createElement("a");
        a.href = url;
        a.download = download.dataset.file;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 30000);
    });
})();
