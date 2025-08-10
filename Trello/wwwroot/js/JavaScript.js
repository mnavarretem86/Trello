$(document).ready(function () {
    // Toggle para mostrar/ocultar contraseña
    $('.toggle-password').click(function () {
        const input = $(this).siblings('input');
        const icon = $(this).find('i');
        if (input.attr('type') === 'password') {
            input.attr('type', 'text');
            icon.removeClass('bi-eye').addClass('bi-eye-slash');
        } else {
            input.attr('type', 'password');
            icon.removeClass('bi-eye-slash').addClass('bi-eye');
        }
    });

    // Mostrar resumen de validación si hay errores
    const validationErrors = @Html.Raw(Json.Serialize(ViewData.ModelState.Any(x => x.Value.Errors.Any())));
    if (validationErrors) {
        $('#validationSummary').removeClass('d-none');
    }

    // Validación en tiempo real
    $('#userEditForm').on('input', 'input, select', function () {
        $(this).removeClass('is-invalid').next('.text-danger').text('');
    });
});