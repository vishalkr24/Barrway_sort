$(document).ready(function () {
    showNavbarNavigation('manage-website');

    renderPage($("#pageCheckId").val());
    setSliderState();
    $("input[name=Is_Published]").on("change", function () {
        if ($("input[name=Is_Published]").is(":checked") == true) {
            $(".slider label[data-check-value=N]").addClass("active");
            $(".slider label[data-check-value=Y]").removeClass("active");
            var form = $('#CompanyWebsite');
            form.validate();
            console.log(form.validate(), "hhjhg");
            if (!form.valid()) {
                const checkbox = document.getElementById("Is_Published");
                checkbox.checked = false;
                return false;
            }
            else {
                submitTemplate();
            }
        } else {
            $(".slider label[data-check-value=Y]").addClass("active");
            $(".slider label[data-check-value=N]").removeClass("active");


            Swal.fire({
                icon: "info",
                title: "Once you unpublish, your website won't be visible to visitors. You can always publish it again by clicking [Publish] button.",
                showConfirmButton: true,
                showCancelButton: true,
            }).then(function (check) {
                if (check.isConfirmed) {
                    Unpublish();
                } else {
                    $('#Is_Published').prop('checked', true);
                    //$(".slider label[data-check-value=N]").addClass("active");
                    //$(".slider label[data-check-value=Y]").removeClass("active");
                }
            });


        }
    })

    // $("input[name=Is_Published]").trigger("change");

    var companyId = localStorage.getItem("COMPANY_ID");

    setTimeout(function () {

        const example_image_upload_handler = (blobInfo, progress) => new Promise((resolve, reject) => {
            const xhr = new XMLHttpRequest();
            xhr.withCredentials = false;
            xhr.open('POST', '/BusinessAdmin/UploadServiceTinyMCEFile');

            xhr.upload.onprogress = (e) => {
                progress(e.loaded / e.total * 100);
            };

            xhr.onload = () => {
                if (xhr.status === 403) {
                    reject({ message: 'HTTP Error: ' + xhr.status, remove: true });
                    return;
                }

                if (xhr.status < 200 || xhr.status >= 300) {
                    reject('HTTP Error: ' + xhr.status);
                    return;
                }

                const json = JSON.parse(xhr.responseText);

                if (!json || typeof json.filePath != 'string') {
                    reject('Invalid JSON: ' + xhr.responseText);
                    return;
                }
                debugger;
                
                resolve(json.filePath);
            };

            xhr.onerror = () => {
                reject('Image upload failed due to a XHR Transport error. Code: ' + xhr.status);
            };

            const formData = new FormData();
            formData.append('file', blobInfo.blob(), blobInfo.filename());
            formData.append("companyCode", localStorage.getItem("COMPANY_CODE"))

            xhr.send(formData);
        });

        tinymce.init({
            selector: 'textarea#COMPANY_SERVICE',
            plugins: 'preview importcss searchreplace autolink autosave save directionality code visualblocks visualchars fullscreen image link media template codesample table charmap pagebreak nonbreaking anchor insertdatetime advlist lists wordcount help charmap quickbars emoticons',
            editimage_cors_hosts: ['picsum.photos'],
            menubar: 'file edit view insert format tools table help',
            toolbar: 'undo redo | bold italic underline strikethrough | fontfamily fontsize blocks | alignleft aligncenter alignright alignjustify | outdent indent |  numlist bullist | forecolor backcolor removeformat | pagebreak | charmap emoticons | fullscreen  preview save print | insertfile image media template link anchor codesample | ltr rtl',
            toolbar_sticky: true,

            autosave_ask_before_unload: true,
            autosave_interval: '30s',
            autosave_prefix: '{path}{query}-{id}-',
            autosave_restore_when_empty: false,
            autosave_retention: '2m',
            image_advtab: true,
            link_list: [
                { title: 'My page 1', value: 'https://www.tiny.cloud' },
                { title: 'My page 2', value: 'http://www.moxiecode.com' }
            ],
            image_list: [
                { title: 'My page 1', value: 'https://www.tiny.cloud' },
                { title: 'My page 2', value: 'http://www.moxiecode.com' }
            ],
            image_class_list: [
                { title: 'None', value: '' },
                { title: 'Some class', value: 'class-name' }
            ],
            importcss_append: true,
            file_picker_callback: (callback, value, meta) => {
                /* Provide file and text for the link dialog */
                if (meta.filetype === 'file') {
                    callback('https://www.google.com/logos/google.jpg', { text: 'My text' });
                }

                /* Provide image and alt text for the image dialog */
                if (meta.filetype === 'image') {
                    callback('https://www.google.com/logos/google.jpg', { alt: 'My alt text' });
                }

                /* Provide alternative source and posted for the media dialog */
                if (meta.filetype === 'media') {
                    callback('movie.mp4', { source2: 'alt.ogg', poster: 'https://www.google.com/logos/google.jpg' });
                }
            },
            templates: [
                { title: 'New Table', description: 'creates a new table', content: '<div class="mceTmpl"><table width="98%%"  border="0" cellspacing="0" cellpadding="0"><tr><th scope="col"> </th><th scope="col"> </th></tr><tr><td> </td><td> </td></tr></table></div>' },
                { title: 'Starting my story', description: 'A cure for writers block', content: 'Once upon a time...' },
                { title: 'New list with dates', description: 'New List with dates', content: '<div class="mceTmpl"><span class="cdate">cdate</span><br><span class="mdate">mdate</span><h2>My List</h2><ul><li></li><li></li></ul></div>' }
            ],
            template_cdate_format: '[Date Created (CDATE): %m/%d/%Y : %H:%M:%S]',
            template_mdate_format: '[Date Modified (MDATE): %m/%d/%Y : %H:%M:%S]',
            height: 600,
            image_caption: true,
            quickbars_selection_toolbar: 'bold italic | quicklink h2 h3 blockquote quickimage quicktable',
            noneditable_class: 'mceNonEditable',
            toolbar_mode: 'sliding',
            contextmenu: 'link image table',
            automatic_uploads: true,
            images_upload_handler: example_image_upload_handler
        });
    }, 500);
    setCountryData();
    /*setCompanyCategory();*/


    SetCompanyDetails(companyId);
    SetCompanyPackageDetails(companyId);

    SetColorPalettes();
});



function SetCompanyPackageDetails(companyId) {
    $.ajax({
        url: '/BusinessAdmin/GetCompanyPackages',
        type: 'POST',
        data: { CompanyId: companyId },
        dataType: 'json',
        success: function (response) {
            if (response.Status) {
                console.log('Success:', response.Data);
            } else {
                console.log('Error:', response.Message);
            }
        },
        error: function (xhr, status, error) {
            console.error('Server Error:', error);

        }
    });
}




function setSliderState() {
    if (IsPulished === "Y") {
        const checkbox = document.getElementById("Is_Published");
        checkbox.checked = true;
        $('#btn_preview').hide();
        $(".slider label[data-check-value=Y]").addClass("active");
        $(".slider label[data-check-value=N]").removeClass("active");
    } else if (IsPulished === "N") {
        const checkbox = document.getElementById("Is_Published");
        checkbox.checked = false;
        $('#btn_preview').show();
        $(".slider label[data-check-value=N]").addClass("active");
        $(".slider label[data-check-value=Y]").removeClass("active");
    }
}

function submitTemplate() {
    let PaletteId = String($("input[name=color-palette]:checked").val());
    let TemplateId = String($("input[name=site-template]:checked").val());
    TemplateId = TemplateId.substring(1, TemplateId.length);
    PaletteId = PaletteId.substring(1, PaletteId.length);
    if (PaletteId != null && PaletteId != "" && TemplateId != null && TemplateId != "") {
        $.ajax({
            url: "/BusinessAdmin/UpdateTemplatePalette",
            method: "POST",
            data: {
                model: {
                    Id: localStorage.getItem("COMPANY_ID"),
                    TEMPLATE_ID: TemplateId,
                    PALETTE_ID: PaletteId
                }
            },
            success: function (response) {
                var page_url = $('#basic-addon3').text() + $('#PAGE_URL').val();
                debugger;
                if (response != null) {
                    Swal.fire({
                        icon: (response.Status) ? "success" : "error",
                        title: (response.Status) ? "Success" : "Error",
                        html: `<h3>You site is published and live online.</p>
                               <input type="text" id="customInput" class="swal2-input" value="${page_url}">
                               <button class="swal2-confirm swal2-styled" onclick="copyText(${response.Status})">Copy</button>`,
                        showConfirmButton: false
                    }).then(function (check) {
                        if (response.Status == true) {
                            //showComapanyWebsiteDetails(1);
                        }
                    });
                }

            }
        })
    } else {
        alert("Please choose and template and color palette.");
    }
}

function copyText(status) {
    var input = document.getElementById("customInput");
    input.select();
    input.setSelectionRange(0, 99999); // For mobile devices

    // Copy the text inside the input
    document.execCommand("copy");

    // Notify the user
    Swal.fire({
        icon: 'success',
        title: 'Copied!',
        text: 'Page url has been copied to clipboard.',
        timer: 1500,
        showConfirmButton: false
    }).then(function (check) {
        if (status == true) {
            showComapanyWebsiteDetails(1);
        }
    });
}

function Unpublish() {
    let PaletteId = String($("input[name=color-palette]:checked").val());
    let TemplateId = String($("input[name=site-template]:checked").val());
    TemplateId = TemplateId.substring(1, TemplateId.length);
    PaletteId = PaletteId.substring(1, PaletteId.length);
    if (PaletteId != null && PaletteId != "" && TemplateId != null && TemplateId != "") {
        $.ajax({
            url: "/BusinessAdmin/UnpublishCompany",
            method: "POST",
            data: {
                model: {
                    Id: localStorage.getItem("COMPANY_ID"),
                    TEMPLATE_ID: TemplateId,
                    PALETTE_ID: PaletteId
                }
            },
            success: function (response) {
                if (response != null && !response.Status) {
                    Swal.fire({
                        icon: (response.Status) ? "success" : "error",
                        title: (response.Status) ? "Success" : "Error",
                        text: (response.Status) ? "Unpublished" : "Something went wong",
                    }).then(function (check) {
                        if (response.Status == true) {
                            showComapanyWebsiteDetails(1);
                        }
                    });
                } else {
                    showComapanyWebsiteDetails(1);
                }

            }
        })
    } else {
        alert("Please choose and template and color palette.");
    }
}






$(document).on("change", "input[name=color-palette]", function () {

    var colorId = $(this).attr("id");
    $("#color-palettes .palette").removeClass("active")
    $("#color-palettes input[name=color-palette]").prop("checked", false);

    $("label[data-color-id = " + colorId + "] .palette").addClass("active");
    $("label[data-color-id = " + colorId + "] input[name=color-palette]").prop("checked", true);
});

$(document).on("change", "input[name=site-template]", function () {

    var colorId = $(this).attr("id");
    $("#site-templates .palette").removeClass("active")
    $("#site-templates input[name=site-template]").prop("checked", false);

    $("label[data-template-id = " + colorId + "] .palette").addClass("active");
    $("label[data-template-id = " + colorId + "] input[name=site-template]").prop("checked", true);
});

function SetColorPalettes() {
    var data = getCompanyWebsitePalette().Data;

    $("#color-palettes").empty();

    if (data != null && data != undefined) {
        let counter = 1;
        data.forEach(x => {
            if ($("#hiddenInputPaletteId").val() == null || $("#hiddenInputPaletteId").val() == "") {
                $("#color-palettes").append(`<label for="c${x.Id}" data-color-id="c${x.Id}">
                                                <input type="radio" name="color-palette" ${(counter == 1) ? "checked" : ""} style="display:none;" id="c${x.Id}" value="c${x.Id}" />
                                                <div class="palette p-6p ${(counter == 1) ? "active" : ""}">
                                                    <div class="palette-item" style="background: ${x.PRIMARY_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.SECONDARY_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.TEXT_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.BACKGROUND_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.SPECIAL_AREA_COLOR}"></div>
                                                </div>
                                            </label>`);
            } else {
                $("#color-palettes").append(`<label for="c${x.Id}" data-color-id="c${x.Id}">
                                                <input type="radio" name="color-palette" ${($("#hiddenInputPaletteId").val() == x.Id) ? "checked" : ""} style="display:none;" id="c${x.Id}" value="c${x.Id}" />
                                                <div class="palette p-6p ${($("#hiddenInputPaletteId").val() == x.Id) ? "active" : ""}">
                                                    <div class="palette-item" style="background: ${x.PRIMARY_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.SECONDARY_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.TEXT_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.BACKGROUND_COLOR}"></div>
                                                    <div class="palette-item" style="background: ${x.SPECIAL_AREA_COLOR}"></div>
                                                </div>
                                            </label>`);
            }

            counter++;
        })
    }

    var colorId = $("#hiddenInputTemplateId").val();
    if (colorId != null && colorId != "") {
        $("#site-templates .palette").removeClass("active")
        $("#site-templates input[name=site-template]").prop("checked", false);

        $("label[data-template-id=t" + colorId + "] .palette").addClass("active");
        $("label[data-template-id=t" + colorId + "] input[name=site-template]").prop("checked", true);
    }

}

$(document).on("change", "#COUNTRY_ID", function () {
    bindCityData($("#COUNTRY_ID option:selected").val());
})

$(document).on("change", "#CITY_ID", function () {
    bindDistrictData($("#CITY_ID option:selected").val());
})


function setCompanyCategory() {
    var response = getCalendarCommonCategory();

    $("#COMPANY_CATEGORY_ID").empty();

    $("#COMPANY_CATEGORY_ID").append(`<option disabled value="-1">Select Company Category</option>`);

    for (var i = 0; i < response.Data.length; i++) {
        $("#COMPANY_CATEGORY_ID").append(`<option value="${response.Data[i].Id}">${response.Data[i].CMN_CATEGORY_NAME}</option>`);
    }
}

function setCountryData() {
    var data = getCountryMaster();

    console.log(data);

    $("#COUNTRY_ID").empty();
    $("#COUNTRY_ID").append(`<option value="-1">Select a Country</option>`);

    if (data.Status == "true" || data.Status == true) {
        for (var i = 0; i < data.Data.length; i++) {

            $("#COUNTRY_ID").append(`<option value="${data.Data[i].Id}">${data.Data[i].COUNTRY_NAME}</option>`);
        }
    }
}

function bindCityData(countryId) {
    var data = getCityMaster(countryId);

    console.log(data);

    $("#CITY_ID").empty();
    $("#CITY_ID").append(`<option value="-1">Select a City</option>`);

    if (data.Status == "true" || data.Status == true) {
        for (var i = 0; i < data.Data.length; i++) {
            $("#CITY_ID").append(`<option value="${data.Data[i].Id}">${data.Data[i].CITY_NAME}</option>`);
        }
    }
}

function bindDistrictData(cityId) {
    var data = getDistrictMaster(cityId);

    console.log(data);

    $("#DISTRICT_ID").empty();
    $("#DISTRICT_ID").append(`<option value="-1">Select a District</option>`);

    if (data.Status == "true" || data.Status == true) {
        for (var i = 0; i < data.Data.length; i++) {
            $("#DISTRICT_ID").append(`<option value="${data.Data[i].Id}">${data.Data[i].DISTRICT_NAME}</option>`);
        }
    }
}

function renderPage(pageName) {

    pageName = parseInt(pageName);

    switch (pageName) {
        case 1:
            $("#div1").show();
            $("#div2").hide();
            $("#div3").hide();
            $("#div4").hide();

            $("#btn1 .nav-link").addClass('active');
            $("#btn2 .nav-link").removeClass('active');
            $("#btn3 .nav-link").removeClass('active');
            $("#btn4 .nav-link").removeClass('active');

            break;
        case 2:
            $("#div1").hide();
            $("#div2").show();
            $("#div3").hide();
            $("#div4").hide();

            $("#btn1 .nav-link").removeClass('active');
            $("#btn2 .nav-link").addClass('active');
            $("#btn3 .nav-link").removeClass('active');
            $("#btn4 .nav-link").removeClass('active');

            break;
        case 3:
            $("#div1").hide();
            $("#div2").hide();
            $("#div3").show();
            $("#div4").hide();

            $("#btn1 .nav-link").removeClass('active');
            $("#btn2 .nav-link").removeClass('active');
            $("#btn3 .nav-link").addClass('active');
            $("#btn4 .nav-link").removeClass('active');

            break;
        case 4:
            $("#div1").hide();
            $("#div2").hide();
            $("#div3").hide();
            $("#div4").show();

            $("#btn1 .nav-link").removeClass('active');
            $("#btn2 .nav-link").removeClass('active');
            $("#btn3 .nav-link").removeClass('active');
            $("#btn4 .nav-link").addClass('active');

            break;
        case 5:
            $("#main-forms").hide();
            $("#div5").show();
            break;
        default:
            $("#div1").show();
            $("#div2").hide();
            $("#div3").hide();
            $("#div4").hide();

            $("#btn1 .nav-link").addClass('active');
            $("#btn2 .nav-link").removeClass('active');
            $("#btn3 .nav-link").removeClass('active');
            $("#btn4 .nav-link").removeClass('active');

            break;
    }
    $("#div" + pageName).show();
}

function SetCompanyDetails(companyId) {
    var data = getSingleCompanyByCompanyId(companyId);

    console.log(companyId, "companyId");
    console.log(data);

    $("#COMPANY_NAME_ENGLISH").val(data.Data.COMPANY_NAME_ENGLISH);
    $("#COMPANY_NAME_CHINESE").val(data.Data.COMPANY_NAME_CHINESE);

    //$("#COMPANY_CATEGORY_ID").val(data.Data.COMPANY_CATEGORY_ID);
    //$("#COMPANY_CATEGORY_ID option[value=" + data.Data.COMPANY_CATEGORY_ID + "]").attr("selected", true);
    //BindCompanySubCategory(data.Data.COMPANY_CATEGORY_ID);
    //$("#COMPANY_SUB_CATEGORY_ID").val(data.Data.COMPANY_SUB_CATEGORY_ID);
    //$("#COMPANY_SUB_CATEGORY_ID option[value=" + data.Data.COMPANY_SUB_CATEGORY_ID + "]").attr("selected", true);
    $("#COUNTRY_ID").val(data.Data.COUNTRY_ID);
    $("#COUNTRY_ID option[value=" + data.Data.COUNTRY_ID + "]").attr("selected", true);
    bindCityData(data.Data.COUNTRY_ID);
    $("#CITY_ID").val(data.Data.CITY_ID);
    $("#CITY_ID option[value=" + data.Data.CITY_ID + "]").attr("selected", true);
    bindDistrictData(data.Data.DISTRICT_ID);
    $("#DISTRICT_ID").val(data.Data.DISTRICT_ID);
    $("#DISTRICT_ID option[value=" + data.Data.DISTRICT_ID + "]").attr("selected", true);

}

function openUploadPhotoModal() {
    $("#uploadPhotoModal").modal("show");
}

function closeUploadPhotoModal() {
    $("#uploadPhotoModal").modal("hide");
}

function setCompanyPhotoAlbum() {
    var data = getCompanyPhotoAlbum(localStorage.getItem("COMPANY_ID"));

    console.log(data);

    if (data.Status) {
        $("#photoAlbumRow").empty();
        for (var i = 0; i < data.Data.length; i++) {
            $("#photoAlbumRow").append(`<div class="col-md-4 mt-4 image-container">
                                        <img src="${data.Data[i].ALBUM_PHOTO_PATH.replace("~", "..")}" class="photo-album" />
                                        <span class="delete-icon" onclick="deletePhotoAlbum(${data.Data[i].Id})">&times;</span>
                                    </div>`)
        }

    }

}

function deletePhotoAlbum(Id) {

    $.ajax({
        url: '/BusinessAdmin/DeleteCompanyPhotoAlbum',
        type: "POST",
        data: {
            Id: Id
        },
        success: function (result) {
            if (result == "Success") {
                setCompanyPhotoAlbum();
            } else {
                console.log(result);
                alert();
            }
        },
        error: function (err) {
            alert(err.statusText);
        }
    });
}

function bindPageUrl(companyCode) {

    $("#PAGE_URL").val("/Marketplace/CompanyDetails?CompanyCode=" + companyCode);

    ///company/CMP00076

}

function savePhotoAlbum() {
    var fileUpload = $("#photoAlbumForm_ALBUM_PHOTO_PATH").get(0);
    var files = fileUpload.files;

    var fileData = new FormData();

    // Looping over all files and add it to FormData object  
    if (files.length <= 0) {
        $("#ALBUM_PHOTO_ERROR").show();
        return;
    } else {
        $("#ALBUM_PHOTO_ERROR").hide();
        for (var i = 0; i < files.length; i++) {
            var fileType = files[i].type.split("/")[1];
            if (fileType == "jpg" || fileType == "png" || fileType == "jpeg" || fileType == "JPG" || fileType == "PNG" || fileType == "JPEG") {

            } else {
                $("#photoAlbumForm_ALBUM_PHOTO_PATH").val("");
                $("#ALBUM_PHOTO_NAME").text("");
                $("#ALBUM_PHOTO_ERROR").show();
                return;
            }
        }


    }

    for (var i = 0; i < files.length; i++) {
        fileData.append(files[i].name, files[i]);
    }

    // Adding one more key to FormData object  
    fileData.append('CompanyCode', localStorage.getItem("COMPANY_CODE"));
    fileData.append('CompanyId', localStorage.getItem("COMPANY_ID"));

    $.ajax({
        url: '/BusinessAdmin/AddCompanyPhotoAlbum',
        type: "POST",
        contentType: false, // Not to set any content header  
        processData: false, // Not to process data  
        data: fileData,
        success: function (result) {
            if (result == "Success") {
                $("#photoAlbumForm_ALBUM_PHOTO_PATH").val("");
                $("#ALBUM_PHOTO_NAME").text("");
                $("#ALBUM_PHOTO_ERROR").hide();
                $("#uploadPhotoModal").modal("hide");
                $(".upload").empty();
                setCompanyPhotoAlbum();
            } else {
                console.log(result);

            }
        },
        error: function (err) {
            alert(err.statusText);
        }
    });
}



//$(document).ready(function () {
//    // Initialize the jQuery Validate plugin on the form
//    $("CompanyWebsite").validate({
//        rules: {
//            COMPANY_CODE: {
//                required: true,
//            },
//            COMPANY_LOGO_PATH: {
//                required: true,
//                extension: "jpg|jpeg|png|gif"
//            },
//            COMPANY_BANNER_PATH: {
//                required: true,
//                extension: "jpg|jpeg|png|gif"
//            },
//            IS_SEARCHABLE_IN_MARKETPLACE: {
//                required: true,
//            },
//            PAGE_URL: {
//                required: true,
//                url: true
//            },
//            COMPANY_NAME_ENGLISH: {
//                required: true,
//            },
//            COMPANY_NAME_CHINESE: {
//                required: true,
//            },
//            COMPANY_ADDRESS: {
//                required: true,
//            },
//            COUNTRY_ID: {
//                required: true,
//                min: 1
//            },
//            CITY_ID: {
//                required: true,
//                min: 1
//            },
//            DISTRICT_ID: {
//                required: true,
//                min: 1
//            },
//            COMPANY_PHONE: {
//                required: true,
//                digits: true
//            },
//            COMPANY_EMAIL: {
//                required: true,
//                email: true
//            },
//            FACEBOOK_URL: {
//                url: true
//            },
//            INSTAGRAM_URL: {
//                url: true
//            },
//            WECHAT_URL: {
//                url: true
//            },
//            TWITTER_URL: {
//                url: true
//            },
//            COMPANY_DESCRIPTION: {
//                required: true,
//                maxlength: 200
//            },
//            Latitude: {
//                required: true,
//                number: true
//            },
//            Longitude: {
//                required: true,
//                number: true
//            },
//            TAGS: {
//                required: true
//            }
//        },
//        messages: {
//            COMPANY_CODE: {
//                required: "Company Code is required",
//            },
//            COMPANY_LOGO_PATH: {
//                required: "Please upload a company logo",
//                extension: "Only image files (jpg, jpeg, png, gif) are allowed"
//            },
//            COMPANY_BANNER_PATH: {
//                required: "Please upload a website banner",
//                extension: "Only image files (jpg, jpeg, png, gif) are allowed"
//            },
//            PAGE_URL: {
//                required: "Page URL is required",
//                url: "Please enter a valid URL"
//            },
//            COMPANY_NAME_ENGLISH: {
//                required: "Company name (English) is required",
//            },
//            COMPANY_NAME_CHINESE: {
//                required: "Company name (Chinese) is required",
//            },
//            COMPANY_ADDRESS: {
//                required: "Company address is required",
//            },
//            COUNTRY_ID: {
//                required: "Please select a country",
//                min: "Please select a valid country"
//            },
//            CITY_ID: {
//                required: "Please select a city",
//                min: "Please select a valid city"
//            },
//            DISTRICT_ID: {
//                required: "Please select a district",
//                min: "Please select a valid district"
//            },
//            COMPANY_PHONE: {
//                required: "Company phone number is required",
//                digits: "Please enter a valid phone number"
//            },
//            COMPANY_EMAIL: {
//                required: "Company email is required",
//                email: "Please enter a valid email address"
//            },
//            COMPANY_DESCRIPTION: {
//                required: "Company description is required",
//                maxlength: "Description cannot exceed 200 words"
//            },
//            Latitude: {
//                required: "Latitude is required",
//                number: "Please enter a valid latitude"
//            },
//            Longitude: {
//                required: "Longitude is required",
//                number: "Please enter a valid longitude"
//            },
//            TAGS: {
//                required: "Tags are required"
//            }
//        },
//        errorElement: "span",
//        errorClass: "invalid-feedback-2",
//        highlight: function (element) {
//            $(element).closest('.form-group').addClass('has-error');
//        },
//        unhighlight: function (element) {
//            $(element).closest('.form-group').removeClass('has-error');
//        },
//        errorPlacement: function (error, element) {
//            if (element.parent('.input-group').length) {
//                error.insertAfter(element.parent());
//            } else {
//                error.insertAfter(element);
//            }
//        }
//    });
//});
