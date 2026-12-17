-- Two-player host safeguard. No edits to saves or item pools.
local mod=RegisterMod("IsaacLAN Return",1)
local game=Game()
local host=HOST_MODE
local forced=false
local seen, waiting, absent, lastType=false,false,0,nil
local function announce(s) Isaac.DebugString("[Return16] "..s) end
local function reset()
    forced=false
    seen,waiting,absent,lastType=false,false,0,nil
end
mod:AddCallback(ModCallbacks.MC_POST_GAME_STARTED,reset)
mod:AddCallback(ModCallbacks.MC_POST_GAME_END,reset)
mod:AddCallback(ModCallbacks.MC_PRE_GAME_EXIT,reset)
local function humans()
    local t,ids={},{}
    for i=0,game:GetNumPlayers()-1 do
        local p=Isaac.GetPlayer(i)
        local m=p:GetMainTwin() or p
        local h=GetPtrHash(m)
        if not ids[h] then ids[h]=true; t[#t+1]=m end
    end
    return t
end
local function resume(reason)
    forced=false
    seen,waiting,absent=false,false,0
    announce(reason)
end
mod:AddCallback(ModCallbacks.MC_POST_UPDATE,function()
    if not host then return end
    local players=humans()
    if #players>2 then reset();return end
    if #players==1 then forced=false end
    if #players==2 and not forced then
        if waiting then
            announce("second entity present; previous type="..tostring(lastType).." current type="..players[2]:GetPlayerType())
        elseif not seen then announce("two players present") end
        lastType=players[2]:GetPlayerType()
        seen,waiting,absent=true,false,0
    elseif seen and #players==1 then
        absent=absent+1
        if absent>=3 and not waiting then
            waiting=true
            announce("waiting for P2")
        end
    end
    if waiting then
        for _,p in ipairs(players) do
            p.ControlsCooldown=math.max(p.ControlsCooldown,2)
            p.Velocity=Vector.Zero
        end
    end
end)
mod:AddCallback(ModCallbacks.MC_PRE_NPC_UPDATE,function() if waiting then return true end end)
mod:AddCallback(ModCallbacks.MC_ENTITY_TAKE_DMG,function() if waiting then return false end end)
mod:AddCallback(ModCallbacks.MC_PRE_PICKUP_COLLISION,function() if waiting then return true end end)
mod:AddCallback(ModCallbacks.MC_POST_RENDER,function()
    if host and seen and not waiting and Input.IsButtonTriggered(Keyboard.KEY_F7,0) then
        forced=true
        waiting=true
        announce("host requested hold")
    end
    if not waiting then return end
    Isaac.RenderText("P2 OFFLINE  /  WAITING",40,50,1,0.65,0.35,1)
    Isaac.RenderText("F8: continue without P2",40,65,1,1,1,1)
    if Input.IsButtonTriggered(Keyboard.KEY_F8,0) then resume("host chose continue") end
end)

