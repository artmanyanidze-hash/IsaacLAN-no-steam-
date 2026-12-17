local mod = RegisterMod("LAN Personal Treasure",1)
local game = Game()
local pending, owners = false, {}
local function roster()
    local list, ids = {}, {}
    for i=0,game:GetNumPlayers()-1 do
        local p=Isaac.GetPlayer(i)
        local main=p:GetMainTwin() or p
        local key=GetPtrHash(main)
        if not ids[key] and not p:IsCoopGhost() and #list<4 then
            list[#list+1]=main
            ids[key]=#list
        end
    end
    return list,ids
end
mod:AddCallback(ModCallbacks.MC_POST_NEW_LEVEL,function() owners={} end)
mod:AddCallback(ModCallbacks.MC_POST_NEW_ROOM,function()
    local room=game:GetRoom()
    pending=room:IsFirstVisit() and room:GetType()==RoomType.ROOM_TREASURE
end)
local function key(p)
    return game:GetRoom():GetSpawnSeed()..":"..p.InitSeed
end
mod:AddCallback(ModCallbacks.MC_POST_UPDATE,function()
    local room=game:GetRoom()
    if not pending or room:GetFrameCount()<2 then return end
    pending=false
    local players=roster()
    if #players<2 or room:GetType()~=RoomType.ROOM_TREASURE then return end
    local items=Isaac.FindByType(EntityType.ENTITY_PICKUP,PickupVariant.PICKUP_COLLECTIBLE,-1,false,false)
    if #items==0 or #items>#players then return end
    for _,entity in ipairs(items) do
        local p=entity:ToPickup()
        if not p or p.SubType<=0 or p.Price~=0 or p.OptionsPickupIndex~=0 then return end
    end
    table.sort(items,function(a,b) return a.InitSeed<b.InitSeed end)
    local rng=RNG()
    rng:SetSeed(room:GetSpawnSeed(),35)
    local delta={Vector(80,0),Vector(-80,0),Vector(0,80)}
    for i=#items+1,#players do
        local pos=room:FindFreePickupSpawnPosition(items[1].Position+delta[i-1],0,true)
        local id=game:GetItemPool():GetCollectible(ItemPoolType.POOL_TREASURE,true,rng:Next())
        if id<=0 then return end
        local p=Isaac.Spawn(EntityType.ENTITY_PICKUP,PickupVariant.PICKUP_COLLECTIBLE,id,pos,Vector.Zero,nil):ToPickup()
        p.Price=0
        p.OptionsPickupIndex=0
        p.ShopItemId=-1
        items[i]=p
    end
    for i,p in ipairs(items) do owners[key(p)]=GetPtrHash(players[i]) end
    Isaac.DebugString("[Coop4] assigned "..#items.." treasure rewards")
end)
local function owner(p)
    if p.SubType<=0 or game:GetRoom():GetType()~=RoomType.ROOM_TREASURE then return end
    local hash=owners[key(p)]
    if not hash then return end
    local _,ids=roster()
    return ids[hash]
end
mod:AddCallback(ModCallbacks.MC_PRE_PICKUP_COLLISION,function(_,p,other)
    local player=other:ToPlayer()
    if not player then return end
    local n=owner(p)
    if n and GetPtrHash(player:GetMainTwin() or player)~=owners[key(p)] then return true end
end,PickupVariant.PICKUP_COLLECTIBLE)
mod:AddCallback(ModCallbacks.MC_POST_PICKUP_RENDER,function(_,p)
    local n=owner(p)
    if n then
        local v=Isaac.WorldToScreen(p.Position)
        Isaac.RenderText("P"..n,v.X-5,v.Y-48,1,1,1,1)
    end
end,PickupVariant.PICKUP_COLLECTIBLE)
