using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Mobile.ViewModels;

public partial class MapViewModel(
    IApiClientService api,
    ILocalDatabaseService localDb,
    SessionService session) : ObservableObject
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private List<LotSummaryDto> _lots = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private HtmlWebViewSource? _mapSource;
    [ObservableProperty] private bool _isSheetVisible;
    [ObservableProperty] private int _selectedLotId;
    [ObservableProperty] private string _selectedLotName = string.Empty;
    [ObservableProperty] private string _selectedLotMeta = string.Empty;
    [ObservableProperty] private string _selectedMoisture = "-- %";
    [ObservableProperty] private string _selectedTemp = "-- °C";
    [ObservableProperty] private string _selectedAction = string.Empty;
    [ObservableProperty] private string _selectedStatusLabel = string.Empty;
    [ObservableProperty] private string _selectedStatusBg = "#E6F4EA";
    [ObservableProperty] private string _selectedStatusText = "#1B6E43";
    [ObservableProperty] private string _modeHint = "Mapa satelital interactivo";

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var lotsRes = await api.GetDashboardSummaryAsync();
            var nodesRes = await api.GetNodesAsync();

            List<IoTNodeDto> nodes = new();
            if (lotsRes.Success && lotsRes.Data is not null)
            {
                _lots = lotsRes.Data.Lots;
                await localDb.SaveLotsCacheAsync(_lots);
                if (nodesRes.Success && nodesRes.Data is not null) nodes = nodesRes.Data;
                ModeHint = "Mapa satelital · Fallback SVG automático sin internet";
            }
            else
            {
                _lots = await localDb.GetCachedLotsAsync();
                ModeHint = "Modo offline · Mapa vectorial SQLite";
            }

            MapSource = new HtmlWebViewSource { Html = BuildMapHtml(_lots, nodes) };
            if (_lots.Count > 0)
            {
                var worst = _lots.OrderByDescending(l => l.HealthStatus).First();
                SelectLot(worst.Id);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void SelectLot(int lotId)
    {
        var lot = _lots.FirstOrDefault(l => l.Id == lotId);
        if (lot is null) return;

        SelectedLotId = lot.Id;
        SelectedLotName = lot.Name;
        SelectedLotMeta = $"{lot.CropName} · {lot.AreaHectares.ToString("0.#", Es).Replace('.', ',')} ha · {lot.CameraCode ?? "CAM"}";
        SelectedMoisture = lot.SoilMoisturePct.HasValue ? $"{lot.SoilMoisturePct.Value.ToString("0.#", Es)} %" : "s/d";
        SelectedTemp = lot.TemperatureC.HasValue ? $"{lot.TemperatureC.Value.ToString("0.#", Es)} °C" : "s/d";
        SelectedAction = lot.RecommendedAction ?? "Monitoreo activo.";
        SelectedStatusLabel = lot.HealthStatus.ToDisplay();
        SelectedStatusBg = lot.HealthStatus switch { LotHealthStatus.Optimo => "#E6F4EA", LotHealthStatus.Alerta => "#FEF3C7", _ => "#FEE2E2" };
        SelectedStatusText = lot.HealthStatus switch { LotHealthStatus.Optimo => "#1B6E43", LotHealthStatus.Alerta => "#B45309", _ => "#B91C1C" };
        IsSheetVisible = true;
    }

    [RelayCommand]
    private void CloseSheet() => IsSheetVisible = false;

    [RelayCommand]
    private async Task DiagnoseSelectedAsync()
    {
        if (SelectedLotId > 0) session.PreselectedLotId = SelectedLotId;
        await Shell.Current.GoToAsync("//diagnostic");
    }

    private static string BuildMapHtml(List<LotSummaryDto> lots, List<IoTNodeDto> nodes)
    {
        var dataJson = JsonSerializer.Serialize(new { lots, nodes }, JsonOpts);
        return """
        <!DOCTYPE html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width,initial-scale=1.0,maximum-scale=1.0,user-scalable=no" />
          <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
          <style>
            html,body,#map,#svgmap{margin:0;padding:0;width:100%;height:100%;background:#4E6146;font-family:system-ui,sans-serif;}
            #svgmap{display:none;}
            .legend{position:fixed;top:12px;left:12px;z-index:999;background:rgba(255,255,255,.94);padding:6px 10px;border-radius:10px;font-size:11.5px;font-weight:600;display:flex;gap:10px;box-shadow:0 2px 8px rgba(0,0,0,.15);}
            .dot{display:inline-flex;align-items:center;gap:4px;} .dot i{width:8px;height:8px;border-radius:2px;display:inline-block;}
          </style>
        </head>
        <body>
          <div id="map"></div>
          <div id="svgmap"></div>
          <div class="legend">
            <span class="dot"><i style="background:#22C55E"></i>Óptimo</span>
            <span class="dot"><i style="background:#EAB308"></i>Alerta</span>
            <span class="dot"><i style="background:#EF4444"></i>Crítico</span>
          </div>
          <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
          <script>
            var payload = __DATA_JSON__;
            var lots = payload.lots || [], nodes = payload.nodes || [];
            var colors = { Optimo:'#22C55E', Alerta:'#EAB308', Critico:'#EF4444' };
            var labels = { Optimo:'Óptimo', Alerta:'Alerta', Critico:'Crítico' };
            function pick(id){ window.location.href = 'oplenty://select-lot/' + id; }
            function ringOf(g){ try { var o = typeof g === 'string' ? JSON.parse(g) : g; return o.coordinates[0]; } catch(e){ return null; } }
            function svgFallback(){
              document.getElementById('map').style.display='none';
              var box = document.getElementById('svgmap'); box.style.display='block';
              var W=420,H=620, minLon=Infinity,maxLon=-Infinity,minLat=Infinity,maxLat=-Infinity;
              lots.forEach(function(l){ var r=ringOf(l.boundaryGeoJson); if(r) r.forEach(function(p){ minLon=Math.min(minLon,p[0]); maxLon=Math.max(maxLon,p[0]); minLat=Math.min(minLat,p[1]); maxLat=Math.max(maxLat,p[1]); }); });
              if(!isFinite(minLon)){ minLon=-79.201; maxLon=-79.189; minLat=-0.251; maxLat=-0.246; }
              var pl=(maxLon-minLon)*0.12||0.002, pa=(maxLat-minLat)*0.22||0.002;
              minLon-=pl; maxLon+=pl; minLat-=pa; maxLat+=pa;
              var px=function(x){return (x-minLon)/(maxLon-minLon)*W;}, py=function(y){return H-(y-minLat)/(maxLat-minLat)*H;};
              var s=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+W+' '+H+'" width="100%" height="100%" preserveAspectRatio="xMidYMid slice">'];
              s.push('<rect width="'+W+'" height="'+H+'" fill="#4E6146"/>');
              lots.forEach(function(l,i){
                var r=ringOf(l.boundaryGeoJson), col=colors[l.healthStatus]||'#22C55E';
                var pts,cx,cy;
                if(r){ pts=r.map(function(p){return px(p[0])+','+py(p[1]);}).join(' '); cx=r.reduce(function(a,p){return a+px(p[0]);},0)/r.length; cy=r.reduce(function(a,p){return a+py(p[1]);},0)/r.length; }
                else { var y=100+i*160; pts='50,'+y+' 370,'+y+' 370,'+(y+120)+' 50,'+(y+120); cx=210; cy=y+60; }
                s.push('<g onclick="pick('+l.id+')" style="cursor:pointer;">');
                s.push('<polygon points="'+pts+'" fill="'+col+'" fill-opacity="0.28" stroke="'+col+'" stroke-width="3.5"/>');
                s.push('<rect x="'+(cx-58)+'" y="'+(cy-14)+'" width="116" height="28" rx="14" fill="rgba(18,43,32,0.9)"/>');
                s.push('<text x="'+cx+'" y="'+(cy+4)+'" text-anchor="middle" fill="#fff" font-size="11.5" font-weight="600">'+l.name+' · '+(labels[l.healthStatus]||'')+'</text></g>');
              });
              s.push('</svg>'); box.innerHTML=s.join('');
            }
            if(typeof L === 'undefined'){ svgFallback(); }
            else {
              try {
                var map = L.map('map').setView([-0.2487,-79.195], 16);
                var errs=0;
                var tl=L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}',{maxZoom:19});
                tl.on('tileerror',function(){ if(++errs>=4){ map.remove(); svgFallback(); }});
                tl.addTo(map);
                var polys=[];
                lots.forEach(function(l){
                  var r=ringOf(l.boundaryGeoJson); if(!r) return;
                  var col=colors[l.healthStatus]||'#22C55E';
                  var poly=L.polygon(r.map(function(p){return [p[1],p[0]];}),{color:col,weight:3,fillColor:col,fillOpacity:0.25}).addTo(map);
                  poly.on('click',function(){ pick(l.id); });
                  polys.push(poly);
                });
                nodes.forEach(function(n){
                  var lot=lots.find(function(x){return x.id===n.landLotId;});
                  var col=lot?(colors[lot.healthStatus]||'#22C55E'):'#22C55E';
                  var ic=L.divIcon({className:'',html:'<div style="width:24px;height:24px;border-radius:50%;background:'+col+';border:2px solid #fff;color:#fff;display:flex;align-items:center;justify-content:center;font-weight:700;font-size:10px;">'+(n.type==='CamaraCultivo'?'C':'S')+'</div>',iconSize:[24,24],iconAnchor:[12,12]});
                  L.marker([n.latitude,n.longitude],{icon:ic}).on('click',function(){ pick(n.landLotId); }).addTo(map);
                });
                if(polys.length>0) map.fitBounds(L.featureGroup(polys).getBounds(),{padding:[26,26]});
              } catch(e){ svgFallback(); }
            }
          </script>
        </body>
        </html>
        """.Replace("__DATA_JSON__", dataJson);
    }
}
