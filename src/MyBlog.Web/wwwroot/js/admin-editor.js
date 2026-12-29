// The publish time is typed in local time and sent as UTC. The field starts disabled, so without this script a time can't be typed and then ignored.
(function () {
    const local = document.getElementById('publish-local');
    const utc = document.getElementById('Input_PublishAt');
    if (!local || !utc) return;

    if (utc.value) {
        const at = new Date(utc.value);
        local.value = new Date(at.getTime() - at.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
    }
    local.form.addEventListener('submit', () => {
        utc.value = local.value ? new Date(local.value).toISOString() : '';
    });
    local.disabled = false;
})();

// Quill rich-text editor for the admin post form. Images are uploaded to /Admin/Uploads and inserted by URL.
(function () {
    const form = document.getElementById('post-form');
    const editor = document.getElementById('editor');
    if (!form || !editor) return;

    const content = document.getElementById('Input_Content');
    const errorBox = document.getElementById('editor-error');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;

    const quill = new Quill(editor, {
        theme: 'snow',
        modules: {
            toolbar: {
                container: [
                    [{ header: [2, 3, false] }],
                    ['bold', 'italic', 'underline'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    [{ align: [] }],
                    ['link', 'blockquote', 'code-block', 'image'],
                    ['clean'],
                ],
                handlers: { image: pickImage },
            },
            // Pasted or dropped images go to the server too; Quill's default would embed data: URLs, which the sanitizer strips.
            uploader: { handler: (range, files) => files.forEach((f, i) => uploadImage(f, range.index + i)) },
        },
    });

    quill.root.setAttribute('aria-label', 'Content');

    function pickImage() {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/jpeg,image/png,image/webp,image/gif';
        input.onchange = () => {
            if (input.files[0]) uploadImage(input.files[0], quill.getSelection(true).index);
        };
        input.click();
    }

    async function uploadImage(file, index) {
        errorBox.textContent = '';
        if (file.size > 5 * 1024 * 1024) {
            errorBox.textContent = 'Image must be 5 MB or less.';
            return;
        }
        const body = new FormData();
        body.append('file', file);
        body.append('__RequestVerificationToken', token);
        try {
            const res = await fetch('/Admin/Uploads', { method: 'POST', body });
            const data = await res.json().catch(() => ({}));
            if (!res.ok) throw new Error(data.error || 'Upload failed.');
            quill.insertEmbed(index, 'image', data.url, 'user');
            quill.setSelection(index + 1);
        } catch (e) {
            errorBox.textContent = e.message;
        }
    }

    form.addEventListener('submit', () => {
        // Semantic HTML gives real <ul>/<ol>/<pre>; Quill's internal markup (<ol><li data-list="bullet">) loses bullets when sanitized.
        // Quill 2.0.3's getSemanticHTML turns every space into &nbsp;, which stops paragraphs wrapping.
        content.value = quill.getLength() > 1 ? quill.getSemanticHTML().replaceAll('&nbsp;', ' ') : '';
    });
})();
