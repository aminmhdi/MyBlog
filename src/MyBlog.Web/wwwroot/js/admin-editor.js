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
        },
    });

    function pickImage() {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/jpeg,image/png,image/webp,image/gif';
        input.onchange = async () => {
            const file = input.files[0];
            if (!file) return;
            errorBox.textContent = '';
            const body = new FormData();
            body.append('file', file);
            body.append('__RequestVerificationToken', token);
            try {
                const res = await fetch('/Admin/Uploads', { method: 'POST', body });
                const data = await res.json().catch(() => ({}));
                if (!res.ok) throw new Error(data.error || 'Upload failed.');
                const range = quill.getSelection(true);
                quill.insertEmbed(range.index, 'image', data.url, 'user');
                quill.setSelection(range.index + 1);
            } catch (e) {
                errorBox.textContent = e.message;
            }
        };
        input.click();
    }

    form.addEventListener('submit', () => {
        content.value = quill.getLength() > 1 ? quill.root.innerHTML : '';
    });
})();
