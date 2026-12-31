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

// Quill rich-text editor for the admin post form. Images and videos come from the file picker (/Admin/Uploads) and are inserted by URL.
(function () {
    const form = document.getElementById('post-form');
    const editor = document.getElementById('editor');
    if (!form || !editor) return;

    const content = document.getElementById('Input_Content');
    const errorBox = document.getElementById('editor-error');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;

    // Quill's own video format is an <iframe> for YouTube and saves as a link; this one is a player for uploaded files.
    class UploadedVideo extends Quill.import('blots/block/embed') {
        static blotName = 'uploadedVideo';
        static tagName = 'VIDEO';
        static create(url) {
            const video = super.create();
            video.setAttribute('src', url);
            video.setAttribute('controls', '');
            video.setAttribute('preload', 'metadata');
            return video;
        }
        static value(video) {
            return video.getAttribute('src');
        }
    }
    Quill.register({ 'formats/uploadedVideo': UploadedVideo });

    const quill = new Quill(editor, {
        theme: 'snow',
        modules: {
            toolbar: {
                container: [
                    [{ header: [2, 3, false] }],
                    ['bold', 'italic', 'underline'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    [{ align: [] }],
                    ['link', 'blockquote', 'code-block', 'image', 'video'],
                    ['clean'],
                ],
                handlers: { image: () => openPicker('image'), video: () => openPicker('video') },
            },
            // Pasted or dropped images go to the server too; Quill's default would embed data: URLs, which the sanitizer strips.
            uploader: { handler: (range, files) => files.forEach((f, i) => upload(f, range.index + i, errorBox)) },
        },
    });

    quill.root.setAttribute('aria-label', 'Content');

    const kinds = {
        image: { title: 'Insert image', accept: 'image/jpeg,image/png,image/webp,image/gif', help: 'JPEG, PNG, WebP or GIF, max 5 MB' },
        video: { title: 'Insert video', accept: 'video/mp4,video/webm', help: 'MP4 or WebM, max 90 MB' },
    };
    const picker = document.getElementById('file-picker');
    const pickerFiles = document.getElementById('picker-files');
    const pickerStatus = document.getElementById('picker-status');
    const pickerUpload = document.getElementById('picker-upload');
    let insertAt = 0;

    async function openPicker(kind) {
        insertAt = quill.getSelection(true).index; // the editor loses its cursor while the window is open
        document.getElementById('picker-title').textContent = kinds[kind].title;
        document.getElementById('picker-help').textContent = kinds[kind].help;
        pickerUpload.accept = kinds[kind].accept;
        pickerFiles.innerHTML = '';
        pickerStatus.textContent = 'Loading files…';
        bootstrap.Modal.getOrCreateInstance(picker).show();
        try {
            const res = await fetch('/Admin/Uploads?handler=Picker&kind=' + kind);
            if (!res.ok || res.redirected) throw new Error(); // an expired sign-in redirects to the login page
            pickerFiles.innerHTML = await res.text();
            pickerStatus.textContent = '';
        } catch {
            pickerStatus.textContent = 'The files could not be loaded. Reload the page and try again.';
        }
    }

    pickerFiles.addEventListener('click', e => {
        const tile = e.target.closest('[data-url]');
        if (tile) insert(tile.dataset.url, insertAt);
    });

    pickerUpload.addEventListener('change', async () => {
        const file = pickerUpload.files[0];
        if (!file) return;
        pickerUpload.disabled = true;
        pickerStatus.textContent = `Uploading ${file.name}…`;
        await upload(file, insertAt, pickerStatus);
        pickerUpload.value = ''; // so the same file can be chosen again
        pickerUpload.disabled = false;
    });

    async function upload(file, index, errorTarget) {
        errorBox.textContent = '';
        try {
            insert(await uploadFile(file, token), index);
        } catch (e) {
            errorTarget.textContent = e.message;
        }
    }

    function insert(url, index) {
        bootstrap.Modal.getInstance(picker)?.hide();
        quill.insertEmbed(index, /\.(mp4|webm)$/.test(url) ? 'uploadedVideo' : 'image', url, 'user');
        quill.setSelection(index + 1);
    }

    form.addEventListener('submit', () => {
        // Semantic HTML gives real <ul>/<ol>/<pre>; Quill's internal markup (<ol><li data-list="bullet">) loses bullets when sanitized.
        // Quill 2.0.3's getSemanticHTML turns every space into &nbsp;, which stops paragraphs wrapping.
        content.value = quill.getLength() > 1 ? quill.getSemanticHTML().replaceAll('&nbsp;', ' ') : '';
    });
})();
