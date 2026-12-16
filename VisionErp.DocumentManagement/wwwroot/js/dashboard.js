// The app can be hosted under a base path, so build URLs from the base the server rendered.
function appUrl(path) {
    return document.body.dataset.base + path;
}

function antiforgeryHeaders() {
    return { 'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value };
}

function saveBlob(blob, fileName) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
}

async function errorMessage(response) {
    try { return (await response.json()).error; } catch (e) { return 'Request failed (' + response.status + ').'; }
}

async function download(url) {
    try {
        const response = await fetch(url);
        if (!response.ok) throw new Error(await errorMessage(response));
        const name = /filename\*?=(?:UTF-8'')?"?([^";]+)/i.exec(response.headers.get('Content-Disposition') || '');
        saveBlob(await response.blob(), name ? decodeURIComponent(name[1]) : 'document');
        showToast('Downloaded', 'Your document is ready.', 'success');
    } catch (e) {
        showToast('Download failed', e.message, 'error');
    }
}

// The file to extract is kept here so a new choice always replaces the previous one.
let extractFile = null;

function onExtractFileSelected(args) {
    const info = args.filesData[0];
    const label = document.getElementById('extractFileName');
    if (!info || !/\.pdf$/i.test(info.name)) {
        showToast('Unsupported file', 'Please choose a PDF file.', 'error');
    } else if (info.size > MAX_FILE_BYTES) {
        showToast('File too large', info.name + ' is larger than 20 MB.', 'error');
    } else {
        extractFile = info.rawFile;
        label.textContent = 'Selected: ' + info.name + ' (' + formatSize(info.size) + ')';
    }
    setTimeout(function () { document.getElementById('extractUploader').ej2_instances[0].clearAll(); }, 0);
}

async function extractText() {
    if (!extractFile) { showToast('No file', 'Please choose a PDF file first.', 'error'); return; }

    const body = new FormData();
    body.append('file', extractFile);
    try {
        const response = await fetch(appUrl('pdf/extract'), { method: 'POST', headers: antiforgeryHeaders(), body: body });
        if (!response.ok) throw new Error(await errorMessage(response));
        const result = await response.json();
        const text = result.pages.map(function (p) { return '--- Page ' + p.page + ' ---\n' + (p.text || '(no text found)'); }).join('\n\n');
        document.getElementById('extractMeta').textContent = result.fileName + ' - ' + result.pageCount + ' page(s)';
        document.getElementById('extractText').value = text;
        document.getElementById('extractResult').hidden = false;
        if (result.pages.every(function (p) { return !p.text; })) {
            showToast('No text found', 'This PDF has no selectable text. It may be a scanned image.', 'error');
        }
    } catch (e) {
        showToast('Extraction failed', e.message, 'error');
    }
}

// ---- Merge list: files are kept here, in the order they will be merged ----
const MERGE_EXTENSIONS = ['doc', 'docx', 'pdf', 'xlsx', 'jpg', 'jpeg', 'png'];
const MAX_FILE_BYTES = 20 * 1024 * 1024;
let mergeFiles = [];

function formatSize(bytes) {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
}

function mergeGrid() { return document.getElementById('mergeGrid').ej2_instances[0]; }

function renderMergeList(selectIndex) {
    const grid = mergeGrid();
    grid.dataSource = mergeFiles.map(function (f, i) {
        const ext = f.name.split('.').pop().toUpperCase();
        return { order: i + 1, name: f.name, format: ext, size: formatSize(f.size) };
    });
    if (selectIndex !== undefined) {
        // Wait for the grid to rebind before selecting the moved row again.
        grid.dataBound = function () { grid.dataBound = null; grid.selectRow(selectIndex); };
    }
    updateMergeButtons();
}

function updateMergeButtons() {
    const grid = mergeGrid();
    const index = grid.getSelectedRowIndexes()[0];
    const hasSelection = index !== undefined;
    document.getElementById('btnMoveUp').ej2_instances[0].disabled = !hasSelection || index === 0;
    document.getElementById('btnMoveDown').ej2_instances[0].disabled = !hasSelection || index === mergeFiles.length - 1;
    document.getElementById('btnRemove').ej2_instances[0].disabled = !hasSelection;
}

function onMergeFilesSelected(args) {
    const rejected = [];
    args.filesData.forEach(function (info) {
        const ext = info.name.split('.').pop().toLowerCase();
        if (MERGE_EXTENSIONS.indexOf(ext) === -1) rejected.push(info.name + ' (unsupported format)');
        else if (info.size > MAX_FILE_BYTES) rejected.push(info.name + ' (larger than 20 MB)');
        else mergeFiles.push(info.rawFile);
    });
    if (rejected.length) showToast('Some files were skipped', rejected.join(', '), 'error');
    renderMergeList();
    // Clear the uploader's own queue so the same file can be chosen again later.
    setTimeout(function () { document.getElementById('mergeUploader').ej2_instances[0].clearAll(); }, 0);
}

function moveMergeFile(step) {
    const index = mergeGrid().getSelectedRowIndexes()[0];
    const target = index + step;
    if (index === undefined || target < 0 || target >= mergeFiles.length) return;
    const moved = mergeFiles.splice(index, 1)[0];
    mergeFiles.splice(target, 0, moved);
    renderMergeList(target);
}

function removeMergeFile() {
    const index = mergeGrid().getSelectedRowIndexes()[0];
    if (index === undefined) return;
    mergeFiles.splice(index, 1);
    renderMergeList();
}

window.addEventListener('load', updateMergeButtons);

async function mergePdfs() {
    const files = mergeFiles;
    if (files.length < 2) { showToast('Not enough files', 'Please add at least two files to merge.', 'error'); return; }

    const body = new FormData();
    files.forEach(function (f) { body.append('files', f); });
    try {
        const response = await fetch(appUrl('pdf/merge'), { method: 'POST', headers: antiforgeryHeaders(), body: body });
        if (!response.ok) throw new Error(await errorMessage(response));
        saveBlob(await response.blob(), 'Merged.pdf');
        showToast('Merged', files.length + ' files merged into Merged.pdf.', 'success');
    } catch (e) {
        showToast('Merge failed', e.message, 'error');
    }
}
