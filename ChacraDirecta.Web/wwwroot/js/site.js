
window.chacra = (function ($) {
    function toast(message, type) {
        type = type || 'success';
        var icon = type === 'success' ? 'bi-check-circle' : (type === 'danger' ? 'bi-x-circle' : 'bi-info-circle');
        var $t = $(
            '<div class="toast align-items-center text-bg-' + type + ' border-0" role="alert">' +
            '<div class="d-flex"><div class="toast-body"><i class="bi ' + icon + ' me-2"></i></div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button></div></div>');
        $t.find('.toast-body').append(document.createTextNode(message));
        $('#toastHost').append($t);
        var t = new bootstrap.Toast($t[0], { delay: 4000 });
        $t.on('hidden.bs.toast', function () { $t.remove(); });
        t.show();
    }

    
    function postJson(url, data) {
        var token = $('input[name="__RequestVerificationToken"]').first().val();
        return $.ajax({
            url: url, type: 'POST', contentType: 'application/json; charset=utf-8',
            data: JSON.stringify(data), dataType: 'json',
            headers: token ? { 'RequestVerificationToken': token } : {}
        });
    }

    return { toast: toast, postJson: postJson };
})(jQuery);

$(function () {
    var ok = $('#tempSuccess').data('msg'); if (ok) chacra.toast(ok, 'success');
    var err = $('#tempError').data('msg'); if (err) chacra.toast(err, 'danger');

    $('#btnSidebar').on('click', function () { $('#sidebar').toggleClass('open'); });

    $('#togglePwd').on('click', function () {
        var $i = $('#Password'), show = $i.attr('type') === 'password';
        $i.attr('type', show ? 'text' : 'password');
        $(this).find('i').toggleClass('bi-eye', !show).toggleClass('bi-eye-slash', show);
    });
});
