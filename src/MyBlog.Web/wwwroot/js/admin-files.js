// Uploads one file to /Admin/Uploads and returns its address, or throws an Error to show the author. admin-editor.js uses it too.
async function uploadFile(file, token) {
    const video = file.type.startsWith('video/');
    // Checked here too, so a file that is too big fails before the upload, not after it.
    if (file.size > (video ? 90 : 5) * 1024 * 1024) throw new Error(video ? 'Video must be 90 MB or less.' : 'Image must be 5 MB or less.');
    const body = new FormData();
    body.append('file', file);
    body.append('__RequestVerificationToken', token);
    const res = await fetch('/Admin/Uploads', { method: 'POST', body });
    const data = await res.json().catch(() => ({})); // an expired sign-in answers with the login page
    if (!data.url) throw new Error(data.error || 'Upload failed. Reload the page and try again.');
    return data.url;
}

// Files page: uploads the chosen files one by one, because the site's proxy limits the size of a request.
(function () {
    const input = document.getElementById('file-upload');
    const list = document.getElementById('file-list');
    if (!input || !list) return;

    const status = document.getElementById('upload-status');
    const errors = document.getElementById('upload-errors');
    const token = input.form.querySelector('input[name="__RequestVerificationToken"]').value;

    input.addEventListener('change', async () => {
        const files = [...input.files];
        const failed = [];
        input.disabled = true;
        errors.textContent = '';
        for (const [i, file] of files.entries()) {
            status.textContent = `Uploading ${i + 1} of ${files.length}: ${file.name}`;
            try {
                await uploadFile(file, token);
            } catch (e) {
                failed.push(`${file.name}: ${e.message}`);
            }
        }
        input.value = ''; // so the same file can be chosen again
        input.disabled = false;
        status.textContent = `${files.length - failed.length} of ${files.length} uploaded.`;
        errors.textContent = failed.join('\n');

        const page = new DOMParser().parseFromString(await (await fetch(location.href)).text(), 'text/html');
        list.innerHTML = page.getElementById('file-list').innerHTML;
    });

    list.addEventListener('click', async e => {
        const button = e.target.closest('[data-copy]');
        if (!button) return;
        await navigator.clipboard.writeText(new URL(button.dataset.copy, location.href).href);
        status.textContent = 'Link copied.';
    });
})();
