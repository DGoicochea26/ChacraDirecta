$(function () {
    var MAX = 5 * 1024 * 1024, $form = $('#frmPago');
    $('#estadoPagoBadge').html(chacra.estadoPago(window.PAGE.estadoPago));
    $('.estado-pago').each(function () { $(this).replaceWith(chacra.estadoPago($(this).data('estado'))); });
    if (!$form.length) return;

    function limpiar() {
        $form.removeClass('was-validated').find('.is-invalid').removeClass('is-invalid');
        $form.find('.form-alert').addClass('d-none');
    }
    function revocar() { var u = $('#preview').data('url'); if (u) URL.revokeObjectURL(u); $('#preview').removeData('url').empty(); }

    $('#comprobante').on('change', function () {
        revocar();
        var f = this.files[0], ext;
        this.setCustomValidity('');
        if (!f) return;
        ext = (f.name.split('.').pop() || '').toLowerCase();
        if (['pdf', 'jpg', 'jpeg', 'png'].indexOf(ext) < 0) { this.setCustomValidity('Formato no permitido'); chacra.toast('Formato no permitido. Usa PDF, JPG o PNG.', 'danger'); return; }
        if (f.size > MAX) { this.setCustomValidity('Archivo muy grande'); chacra.toast('El archivo supera el máximo de 5 MB.', 'danger'); return; }
        var url = URL.createObjectURL(f);
        $('#preview').data('url', url);
        if (ext === 'pdf') $('#preview').html('<div class="border rounded p-3 bg-light"><i class="bi bi-file-earmark-pdf text-danger fs-4"></i> ' + chacra.esc(f.name) + ' <small class="text-muted">(' + Math.round(f.size / 1024) + ' KB)</small></div>');
        else $('#preview').html('<img src="' + url + '" alt="Vista previa" class="img-fluid rounded border" style="max-height:260px" />');
    });

    $form.on('submit', function (e) {
        e.preventDefault();
        limpiar();
        if (!this.checkValidity() || !this.comprobante.files.length) {
            $form.addClass('was-validated');
            if (!this.comprobante.files.length) $('#comprobante').addClass('is-invalid');
            return;
        }
        var $btn = $form.find('[type=submit]'), original = $btn.html();
        $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm me-1"></span>Enviando…');
        chacra.postForm('/Pagos/Registrar', new FormData(this)).done(function (res) {
            chacra.toast(res.message, 'success');
            setTimeout(function () { window.location.reload(); }, 700);
        }).fail(function (xhr) {
            var r = xhr.responseJSON;
            if (xhr.status === 400 && r && r.errors) {
                $.each(r.errors, function (f, m) {
                    $form.find('[name="' + f + '"]').addClass('is-invalid');
                    $form.find('[data-error-for="' + f + '"]').text(m);
                });
            }
            if (r && r.message && xhr.status !== 401) $form.find('.form-alert').removeClass('d-none').text(r.message); else chacra.fail(xhr);
            $btn.prop('disabled', false).html(original);
        });
    });
});
