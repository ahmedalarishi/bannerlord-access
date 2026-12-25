<#
.SYNOPSIS
Decides how the game leaves at the end of a check start. Dot-source it and call Close-Bannerlord.

.DESCRIPTION
tools\smoke-start.ps1 hands in the four steps that touch the game, each as a script block. Which
of them are taken, and what the start is told of it, is decided here, apart from any of them
(round 169). This file looks for no program, asks none and ends none by itself: it calls what it is
handed and nothing else. So a test loads it alone, hands in stand-ins, and cannot reach a game that
somebody plays. A test holds the file to that.
#>

# Closes the game by the steps that are handed in, and gives back two things: Cleanly, whether the
# game was there, was asked to close and left by itself; and Says, the sentence for whoever reads the
# start. FindGame gives the running game, or nothing. Each other step is handed that game: AskToClose
# asks it as a player does, HasLeft waits for it and says whether it is gone, EndByForce ends it.
function Close-Bannerlord([scriptblock]$FindGame, [scriptblock]$AskToClose, [scriptblock]$HasLeft, [scriptblock]$EndByForce) {
    $game = & $FindGame
    if (-not $game) {
        return @{ Cleanly = $false; Says = "The game was NOT there to be closed: it had ended by itself, or it never came up." }
    }
    $null = & $AskToClose $game
    if (& $HasLeft $game) {
        return @{ Cleanly = $true; Says = "The game closed by itself when asked." }
    }
    $null = & $EndByForce $game
    return @{ Cleanly = $false; Says = "The game did NOT close when asked, and was ended by force: its next start will ask about safe mode." }
}
