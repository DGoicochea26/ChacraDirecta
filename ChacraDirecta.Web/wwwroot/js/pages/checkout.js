$(function () {
    var $form = $('#frmCheckout'), sub = parseFloat($('#resSubtotal').data('valor')) || 0;

    $('#zonaId').on('change', function () {
        var c = parseFloat($(this).find('option:selected').data('costo'));
        if (isNaN(c)) { $('#resEnvio').text('—'); $('#resTotal').text(chacra.money(sub)); return; }
        $('#resEnvio').text(chacra.money(c));
        $('#resTotal').text(chacra.money(sub + c));
    });

    $('#btnConfirmar').on('click', function () {
        var form = $form[0], $btn = $(this);
        $form.find('.is-invalid').removeClass('is-invalid');
        $form.find('.form-alert').addClass('d-none');
        if (!form.checkValidity()) { $form.addClass('was-validated'); return; }

        var original = $btn.html();
        $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm me-1"></span>Registrando…');
        chacra.postJson('/Carrito/Confirmar', {
            zonaId: parseInt($('#zonaId').val(), 10),
            direccionEntrega: $.trim($('#direccionEntrega').val()),
            fechaEntrega: $('#fechaEntrega').val(),
            claveIdempotencia: $('#clave').val()
        }).done(function (res) {
            chacra.toast('Pedido ' + res.codigo + ' registrado.', 'success');
            window.location.href = res.url;
        }).fail(function (xhr) {
            var r = xhr.responseJSON;
            if (xhr.status === 400 && r && r.errors) {
                $.each(r.errors, function (f, m) {
                    $form.find('[name="' + f + '"]').addClass('is-invalid');
                    $form.find('[data-error-for="' + f + '"]').text(m);
                });
            }
            if (r && r.message && xhr.status !== 401) $form.find('.form-alert').removeClass('d-none').text(r.message);
            else chacra.fail(xhr);
            
            $btn.prop('disabled', false).html(original);
        });
    });
});
