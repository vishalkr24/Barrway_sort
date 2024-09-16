$(document).ready(function () {
    $("#nv-company-basic-information").addClass("active");
    $("#txtCommonCurrentCompanyCode").val($("#txtCurrentCompanyCode").val());



})

function openCompanyChat() {
    window.location.href = "/Useradmin/Index#/user/inbox/" + $("#txtCurrentCompanyCode").val();
}